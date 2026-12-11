import argparse
import csv
import datetime
import json
import math
import os
import re
import statistics
import subprocess
import sys
from collections import defaultdict

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
BASELINE = os.path.join(HERE, "baseline.json")
FLOOR = {"m/s": 0.05, "m": 0.1, "cm": 1.0, "cm/s": 0.1, "deg": 0.5, "deg/s": 0.2, "s": 0.1, "N s": 0.0, "hp": 1.0, "%": 1.0, "count": 0.0}
RELATIVE = {"N s": 0.02}
NOISE_MARGIN = 3.0
STOPPED = "(measuring stopped)"
MEASURES = {}


class MetricError(Exception):
    pass


def measures(*names):
    def register(measure):
        for name in names:
            MEASURES[name] = measure
        return measure
    return register


class Track:
    def __init__(self, rows):
        self.rows = rows
        heading = None
        for row in rows:
            heading = row["yaw"] if heading is None else heading + (row["yaw"] - heading + 180.0) % 360.0 - 180.0
            row["heading"] = heading
            row["ground"] = math.hypot(row["vx"], row["vz"])

    def window(self, t0=-math.inf, t1=math.inf):
        rows = [row for row in self.rows if t0 - 1e-6 <= row["t"] <= t1 + 1e-6]
        if not rows:
            raise MetricError(f"no samples between {t0} and {t1} s")
        return rows

    def at(self, key, t):
        rows = self.rows
        if t <= rows[0]["t"]:
            return rows[0][key]
        for a, b in zip(rows, rows[1:]):
            if t <= b["t"]:
                return a[key] + (b[key] - a[key]) * (t - a["t"]) / (b["t"] - a["t"])
        return rows[-1][key]

    def start(self, key):
        return self.rows[0][key]

    def end(self, key):
        return self.rows[-1][key]

    def max(self, key, t0=-math.inf, t1=math.inf):
        return max(row[key] for row in self.window(t0, t1))

    def min(self, key, t0=-math.inf, t1=math.inf):
        return min(row[key] for row in self.window(t0, t1))

    def peak(self, key, t0=-math.inf, t1=math.inf):
        return max(abs(row[key]) for row in self.window(t0, t1))

    def mean(self, key, t0, t1):
        rows = self.window(t0, t1)
        return sum(row[key] for row in rows) / len(rows)

    def cross(self, key, level, t0=-math.inf, rising=False):
        rows = self.window(t0)
        for a, b in zip(rows, rows[1:]):
            if (a[key] < level <= b[key]) if rising else (a[key] > level >= b[key]):
                return a["t"] + (b["t"] - a["t"]) * (level - a[key]) / (b[key] - a[key])
        raise MetricError(f"{key} never crosses {level}")

    def flat(self, t0, t1):
        return math.hypot(self.at("x", t1) - self.at("x", t0), self.at("z", t1) - self.at("z", t0))

    def flight(self, t0):
        takeoff = None
        for row in self.window(t0):
            if takeoff is None and row["grounded"] == 0:
                takeoff = row
            elif takeoff is not None and row["grounded"] > 0:
                return takeoff, row
        raise MetricError("never left the ground and came back")


class Run:
    def __init__(self, base):
        tracks = defaultdict(list)
        with open(base + ".samples.csv", newline="") as samples:
            for row in csv.DictReader(samples):
                vehicle = row.pop("vehicle")
                tracks[vehicle].append({key: float(value) if value != "" else None for key, value in row.items()})
        self.tracks = {vehicle: Track(rows) for vehicle, rows in tracks.items()}
        with open(base + ".events.csv", newline="") as events:
            self.events = list(csv.DictReader(events))
        for event in self.events:
            for key in ("t", "relativeSpeed", "impulse"):
                event[key] = float(event[key])
        self.walker = None
        if os.path.exists(base + ".player.csv"):
            with open(base + ".player.csv", newline="") as player:
                rows = [{key: value if key == "on" else float(value) for key, value in row.items()} for row in csv.DictReader(player)]
            if rows:
                self.walker = Track(rows)

    def __getitem__(self, vehicle):
        if vehicle not in self.tracks:
            raise MetricError(f"no samples for {vehicle}")
        return self.tracks[vehicle]

    def when(self, vehicle, command):
        for event in self.events:
            if event["vehicle"] == vehicle and event["event"].startswith(command):
                return event["t"]
        raise MetricError(f"{vehicle} never got {command}")

    def contacts(self, vehicle, other, kind="hit"):
        return [e for e in self.events if e["vehicle"] == vehicle and e["other"] == other and e["event"] == kind]

    def first_hit(self, vehicle, other):
        hits = self.contacts(vehicle, other)
        if not hits:
            raise MetricError(f"{vehicle} never hit {other}")
        return hits[0]

    @property
    def player(self):
        if self.walker is None:
            raise MetricError("no player samples")
        return self.walker

    def landings(self, who="Player"):
        found = []
        for event in self.events:
            if event["vehicle"] == who and event["event"].startswith("land "):
                fields = dict(part.split("=", 1) for part in event["event"].split()[1:])
                found.append({"t": event["t"], "on": event["other"], **{key: float(value) for key, value in fields.items()}})
        return found

    def landing(self, index):
        found = self.landings()
        if index >= len(found):
            raise MetricError(f"only {len(found)} landings")
        return found[index]

    def tagged(self, vehicle, prefix):
        found = []
        for event in self.events:
            if event["vehicle"] == vehicle and event["event"].startswith(prefix):
                fields = {}
                for part in event["event"].split():
                    key, _, value = part.partition("=")
                    if value:
                        try:
                            fields[key] = float(value)
                        except ValueError:
                            fields[key] = value
                found.append({**event, **fields})
        return found

    def said(self, pattern, who="Player"):
        found = []
        for event in self.events:
            match = re.fullmatch(pattern, event["event"]) if event["vehicle"] == who else None
            if match:
                fields = {key: float(value) if re.fullmatch(r"-?[\d.]+", value) else value for key, value in match.groupdict().items()}
                found.append({**event, **fields})
        return found

    def peak_impulse(self, vehicle, other):
        touches = [e for kind in ("hit", "separate", "touching") for e in self.contacts(vehicle, other, kind)]
        if not touches:
            raise MetricError(f"{vehicle} never touched {other}")
        return max(e["impulse"] for e in touches)


def measure(name, run):
    found = {}

    def metric(label, unit, value):
        try:
            found[label] = (float(value()), unit, "")
        except (MetricError, ArithmeticError, LookupError, TypeError, ValueError) as error:
            found[label] = (None, unit, str(error))

    try:
        MEASURES.get(name, generic)(metric, run)
    except (MetricError, ArithmeticError, LookupError, TypeError, ValueError) as error:
        found[STOPPED] = (None, "", str(error))
    return found


def generic(m, r):
    for name, k in r.tracks.items():
        m(f"{name} top speed", "m/s", lambda: k.max("speed"))
        m(f"{name} max roll", "deg", lambda: k.peak("roll"))
        m(f"{name} max pitch", "deg", lambda: k.peak("pitch"))
        m(f"{name} heading change", "deg", lambda: k.end("heading") - k.start("heading"))
        m(f"{name} moved", "m", lambda: k.flat(k.start("t"), k.end("t")))
        m(f"{name} height at the end", "m", lambda: k.end("y"))


def drive(m, r, name):
    w = r[name]
    turn, straight = r.when(name, "Rudder=1"), r.when(name, "Rudder=0")
    m("top speed", "m/s", lambda: w.max("speed", 0.0, turn))
    m("time to 11 m/s", "s", lambda: w.cross("speed", 11.0, rising=True))
    m("turn rate", "deg/s", lambda: w.mean("yawRate", straight - 2.0, straight))
    m("max roll in the turn", "deg", lambda: w.peak("roll", turn, straight + 1.0))
    m("heading at the end", "deg", lambda: w.end("heading"))


def jump(m, w, t0):
    takeoff, touchdown = w.flight(t0)
    landed = touchdown["t"]
    m("launch speed", "m/s", lambda: takeoff["speed"])
    m("air time", "s", lambda: landed - takeoff["t"])
    m("jump length", "m", lambda: math.hypot(touchdown["x"] - takeoff["x"], touchdown["z"] - takeoff["z"]))
    m("pitch at touchdown", "deg", lambda: touchdown["pitch"])
    m("max pitch after landing", "deg", lambda: w.peak("pitch", landed, landed + 2.0))
    m("max roll after landing", "deg", lambda: w.peak("roll", landed))
    m("speed 1 s after landing", "m/s", lambda: w.at("speed", landed + 1.0))


def climb(m, r, name):
    k = r[name]
    up, hold, down = r.when(name, "Climb=1"), r.when(name, "Climb=0"), r.when(name, "Climb=-1")
    m("climb rate", "m/s", lambda: k.max("vy", up, hold))
    m("height gained", "m", lambda: k.at("y", hold) - k.at("y", up))
    m("sink rate", "m/s", lambda: -k.min("vy", down))
    m("altitude at the end", "m", lambda: k.end("altitude"))
    m("max pitch", "deg", lambda: k.peak("pitch"))
    m("max roll", "deg", lambda: k.peak("roll"))


def collision(m, r, striker, struck):
    hit = r.first_hit(striker, struck)
    m("impact time", "s", lambda: hit["t"])
    m("closing speed", "m/s", lambda: hit["relativeSpeed"])
    m("peak impulse", "N s", lambda: r.peak_impulse(striker, struck))
    return r[striker], r[struck], hit["t"]


@measures("wagon-parked")
def wagon_parked(m, r):
    w = r["Wagon"]
    m("settled height", "m", lambda: w.end("y"))
    m("settled pitch", "deg", lambda: w.end("pitch"))
    m("creep", "cm/s", lambda: w.flat(5.0, w.end("t")) / (w.end("t") - 5.0) * 100.0)


@measures("wagon-drive")
def wagon_drive(m, r):
    drive(m, r, "Wagon")


@measures("warwagon-drive")
def warwagon_drive(m, r):
    drive(m, r, "WarWagon")


@measures("wagon-ramp", "wagon-jump")
def wagon_jumps(m, r):
    jump(m, r["Wagon"], 2.0)


@measures("wagon-on-raft")
def wagon_on_raft(m, r):
    w = r["Wagon"]
    m("lowest point", "m", lambda: w.min("y", 1.0))
    m("height at the end", "m", lambda: w.end("y"))
    m("pitch at the end", "deg", lambda: w.end("pitch"))


@measures("wagon-brake")
def wagon_brake(m, r):
    b, c = r["Brake"], r["Coast"]
    call, coast = r.when("Brake", "Notch=0"), r.when("Coast", "Notch=2")
    m("speed at the call", "m/s", lambda: b.at("speed", call))
    m("Brake stopping distance", "m", lambda: b.flat(call, b.cross("speed", 0.0, call)))
    m("Brake stopping time", "s", lambda: b.cross("speed", 0.0, call) - call)
    m("Brake max nose-down pitch", "deg", lambda: b.max("pitch", call, b.cross("speed", 0.0, call)))
    m("Coast stopping distance", "m", lambda: c.flat(coast, c.cross("speed", 0.05, coast)))
    m("Coast stopping time", "s", lambda: c.cross("speed", 0.05, coast) - coast)


@measures("wagon-turns")
def wagon_turns(m, r):
    for name in ("Slow", "Half", "Full"):
        w = r[name]
        start, end = r.when(name, "Rudder=1"), w.end("t")
        m(f"{name} turn radius", "m", lambda: w.mean("ground", end - 4.0, end) / math.radians(abs(w.mean("yawRate", end - 4.0, end))))
        m(f"{name} speed in the turn", "m/s", lambda: w.mean("ground", end - 4.0, end))
        m(f"{name} max roll", "deg", lambda: w.peak("roll", start))


@measures("wagon-wheel-loss")
def wagon_wheel_loss(m, r):
    for name in ("FrontLeft", "RearRight"):
        w = r[name]
        loss = r.when(name, "Damage")
        m(f"{name} heading change", "deg", lambda: w.end("heading") - w.at("heading", loss))
        m(f"{name} sideways drift", "m", lambda: w.end("x") - w.at("x", loss))
        m(f"{name} max roll", "deg", lambda: w.peak("roll", loss))
        m(f"{name} speed at the end", "m/s", lambda: w.end("speed"))
        m(f"{name} hull hits on the ground", "count", lambda: len(r.contacts(name, "Ground")))


@measures("wagon-slopes")
def wagon_slopes(m, r):
    for angle in (5, 10, 15):
        name = f"Slope{angle}"
        w = r[name]
        power = r.when(name, "Notch=6")
        m(f"{name} moved uphill at Stop", "m", lambda: (w.at("z", power) - w.at("z", 1.0)) / math.cos(math.radians(angle)))
        m(f"{name} speed at Stop", "m/s", lambda: w.at("speed", power))
        m(f"{name} speed under full power", "m/s", lambda: w.end("speed"))


@measures("skiff-climb")
def skiff_climb(m, r):
    climb(m, r, "Skiff")


@measures("gunship-climb")
def gunship_climb(m, r):
    climb(m, r, "Gunship")


@measures("skiff-sail")
def skiff_sail(m, r):
    up, down = r["SailUp"], r["SailDown"]
    engine, lowered = r.when("SailUp", "Notch=6"), r.when("SailUp", "Sail=0")
    m("SailUp speed after 15 s", "m/s", lambda: up.at("speed", 15.0))
    m("SailDown speed after 15 s", "m/s", lambda: down.at("speed", 15.0))
    m("SailUp top speed under power", "m/s", lambda: up.max("speed", engine, lowered))
    m("SailDown top speed under power", "m/s", lambda: down.max("speed", engine))
    m("SailUp speed at the end", "m/s", lambda: up.end("speed"))


@measures("skiff-cell-loss")
def skiff_cell_loss(m, r):
    k = r["Skiff"]
    loss = r.when("Skiff", "Damage")
    m("sink rate", "m/s", lambda: -k.min("vy", loss))
    m("list at the end", "deg", lambda: k.end("roll"))
    m("pitch at the end", "deg", lambda: k.end("pitch"))
    m("altitude at the end", "m", lambda: k.end("altitude"))


@measures("skiff-turns")
def skiff_turns(m, r):
    for name in ("Slow", "Half", "Full"):
        k = r[name]
        start, end = r.when(name, "Rudder=1"), k.end("t")
        rate = k.mean("yawRate", end - 4.0, end)
        m(f"{name} turn rate", "deg/s", lambda: rate)
        m(f"{name} time to 90% of it", "s", lambda: k.cross("yawRate", 0.9 * rate, start, rising=True) - start)
        m(f"{name} speed in the turn", "m/s", lambda: k.mean("speed", end - 4.0, end))
        m(f"{name} bank", "deg", lambda: k.mean("roll", end - 4.0, end))


@measures("skiff-gusts")
def skiff_gusts(m, r):
    h, c = r["Hover"], r["Cross"]
    end = h.end("t")
    m("Hover drift", "m", lambda: h.flat(1.0, end))
    m("Hover drift heading", "deg", lambda: math.degrees(math.atan2(h.end("x") - h.at("x", 1.0), h.end("z") - h.at("z", 1.0))))
    m("Hover heading change", "deg", lambda: h.end("heading") - h.start("heading"))
    m("Hover max roll", "deg", lambda: h.peak("roll"))
    m("Hover height range", "m", lambda: h.max("y") - h.min("y"))
    m("Cross drift off its track", "m", lambda: c.end("x") - c.at("x", 1.0))
    m("Cross heading change", "deg", lambda: c.end("heading") - c.start("heading"))
    m("Cross max roll", "deg", lambda: c.peak("roll"))
    m("Cross height range", "m", lambda: c.max("y") - c.min("y"))


@measures("skiff-engine-loss")
def skiff_engine_loss(m, r):
    k = r["Skiff"]
    loss = r.when("Skiff", "Damage")
    m("speed at the loss", "m/s", lambda: k.at("speed", loss))
    m("speed 10 s later", "m/s", lambda: k.at("speed", loss + 10.0))
    m("speed at the end", "m/s", lambda: k.end("speed"))
    m("pitch change", "deg", lambda: k.end("pitch") - k.at("pitch", loss))
    m("height change", "m", lambda: k.end("y") - k.at("y", loss))
    m("heading change", "deg", lambda: k.end("heading") - k.at("heading", loss))


@measures("skiff-ceiling")
def skiff_ceiling(m, r):
    k = r["Skiff"]
    climbing, end = r.when("Skiff", "Climb=1"), k.end("t")
    m("climb rate", "m/s", lambda: k.mean("vy", climbing + 8.0, climbing + 28.0))
    m("time to 300 m", "s", lambda: k.cross("y", 300.0, climbing, rising=True) - climbing)
    m("highest point", "m", lambda: k.max("y"))
    m("bob over the last 10 s", "m", lambda: k.max("y", end - 10.0) - k.min("y", end - 10.0))
    m("height at the end", "m", lambda: k.end("y"))


@measures("air-touchdown")
def air_touchdown(m, r):
    for name in ("Skiff", "Gunship"):
        k = r[name]
        landed = lambda: r.first_hit(name, "Ground")
        m(f"{name} touchdown time", "s", lambda: landed()["t"])
        m(f"{name} touchdown speed", "m/s", lambda: landed()["relativeSpeed"])
        m(f"{name} touchdown impulse", "N s", lambda: r.peak_impulse(name, "Ground"))
        m(f"{name} bounce", "m", lambda: k.max("y", landed()["t"]) - k.at("y", landed()["t"]))
        m(f"{name} max tilt after touchdown", "deg", lambda: max(k.peak("pitch", landed()["t"]), k.peak("roll", landed()["t"])))


@measures("skiff-sail-wind")
def skiff_sail_wind(m, r):
    c, h = r["Cross"], r["Head"]
    power, end = r.when("Cross", "Notch=6"), c.end("t")
    m("Cross drift speed before power", "m/s", lambda: c.at("vx", power))
    m("Cross lean before power", "deg", lambda: c.mean("roll", power - 5.0, power))
    m("Cross speed under power", "m/s", lambda: c.end("speed"))
    m("Cross heading change", "deg", lambda: c.end("heading") - c.start("heading"))
    m("Head speed before power", "m/s", lambda: h.at("speed", power))
    m("Head speed under power", "m/s", lambda: h.end("speed"))
    m("Head pitch under power", "deg", lambda: h.mean("pitch", end - 5.0, end))


@measures("wagons-headon")
def wagons_headon(m, r):
    a, b, hit = collision(m, r, "WagonA", "WagonB")
    m("WagonA max pitch", "deg", lambda: a.peak("pitch", hit))
    m("WagonA speed at the end", "m/s", lambda: a.end("speed"))
    m("WagonB speed at the end", "m/s", lambda: b.end("speed"))


@measures("wagons-tbone")
def wagons_tbone(m, r):
    b, a, hit = collision(m, r, "WagonB", "WagonA")
    m("WagonA max roll", "deg", lambda: a.peak("roll", hit))
    m("WagonA shoved", "m", lambda: a.flat(hit, a.end("t")))
    m("WagonB speed at the end", "m/s", lambda: b.end("speed"))


@measures("wagons-glance-30", "wagons-glance-60")
def wagons_glance(m, r):
    b, a, hit = collision(m, r, "WagonB", "WagonA")
    after = hit + 0.5
    m("WagonB speed 0.5 s after the hit", "m/s", lambda: b.at("speed", after))
    m("WagonB deflection 0.5 s after the hit", "deg", lambda: b.at("heading", after) - b.at("heading", hit))
    m("WagonA spin 0.5 s after the hit", "deg", lambda: a.at("heading", after) - a.at("heading", hit))
    m("WagonA shoved 0.5 s after the hit", "m", lambda: a.flat(hit, after))
    m("WagonA max roll in the 0.5 s after the hit", "deg", lambda: a.peak("roll", hit, after))


@measures("skiffs-headon")
def skiffs_headon(m, r):
    a, b, hit = collision(m, r, "SkiffA", "SkiffB")
    m("SkiffA max pitch", "deg", lambda: a.peak("pitch", hit))
    m("SkiffB max pitch", "deg", lambda: b.peak("pitch", hit))
    m("SkiffA speed at the end", "m/s", lambda: a.end("speed"))


def ram(m, r, striker, struck):
    s, t, hit = collision(m, r, striker, struck)
    m(f"{striker} ride-up", "m", lambda: s.max("y", hit) - s.at("y", hit))
    m(f"{striker} max pitch", "deg", lambda: s.peak("pitch", hit))
    m(f"{striker} speed at the end", "m/s", lambda: s.end("speed"))
    m(f"{struck} max roll", "deg", lambda: t.peak("roll", hit))
    m(f"{struck} shoved", "m", lambda: t.flat(hit, t.end("t")))
    m(f"{struck} height lost", "m", lambda: t.at("y", hit) - t.min("y", hit))


@measures("skiff-rams-wagon")
def skiff_rams_wagon(m, r):
    ram(m, r, "Skiff", "Wagon")


@measures("gunship-rams-warwagon")
def gunship_rams_warwagon(m, r):
    ram(m, r, "Gunship", "WarWagon")


@measures("gunship-rams-gunship")
def gunship_rams_gunship(m, r):
    ram(m, r, "Rammer", "Target")


@measures("skiff-lands-on-wagon")
def skiff_lands_on_wagon(m, r):
    k, w = r["Skiff"], r["Wagon"]
    hit = r.first_hit("Skiff", "Wagon")
    m("touchdown time", "s", lambda: hit["t"])
    m("touchdown speed", "m/s", lambda: hit["relativeSpeed"])
    m("Skiff height at the end", "m", lambda: k.end("y"))
    m("Skiff altitude at the end", "m", lambda: k.end("altitude"))
    m("Wagon max roll", "deg", lambda: w.peak("roll", hit["t"]))
    m("Wagon max pitch", "deg", lambda: w.peak("pitch", hit["t"]))


@measures("wagon-under-skiff")
def wagon_under_skiff(m, r):
    k, w = r["Skiff"], r["Wagon"]
    m("hits", "count", lambda: len(r.contacts("Wagon", "Skiff")))
    m("Skiff lowest altitude reading", "m", lambda: k.min("altitude", 1.0))
    m("Skiff height range", "m", lambda: k.max("y", 1.0) - k.min("y", 1.0))
    m("Skiff max roll", "deg", lambda: k.peak("roll"))
    m("Wagon speed at the end", "m/s", lambda: w.end("speed"))


def aboard(m, r, vehicle):
    m("still aboard at the end", "count", lambda: 1.0 if r.player.end("on") == vehicle else 0.0)


@measures("player-jump-skiff")
def player_jump_skiff(m, r):
    standing = lambda: r.landings()[:4]
    m("landings", "count", lambda: len(r.landings()))
    m("standing jumps: largest landing offset", "m", lambda: max(l["offset"] for l in standing()))
    m("standing jumps: lowest apex", "m", lambda: min(l["apex"] for l in standing()))
    m("air time", "s", lambda: r.landing(0)["air"])
    m("sprint speed", "m/s", lambda: r.player.max("speed"))
    m("sprint jump landing offset", "m", lambda: r.landing(4)["offset"])
    aboard(m, r, "Skiff")


@measures("player-jump-wagon")
def player_jump_wagon(m, r):
    m("landings", "count", lambda: len(r.landings()))
    m("largest landing offset", "m", lambda: max(l["offset"] for l in r.landings()))
    m("lowest apex", "m", lambda: min(l["apex"] for l in r.landings()))
    m("highest apex", "m", lambda: max(l["apex"] for l in r.landings()))
    aboard(m, r, "Wagon")


@measures("player-sprint-deck")
def player_sprint_deck(m, r):
    p = r.player
    go, stop = r.when("Player", "Sprint=1"), r.when("Player", "Move=0")
    m("sprint speed", "m/s", lambda: p.max("speed", go, stop))
    m("distance sprinted", "m", lambda: p.flat(go, stop + 1.0))
    m("standing drift after stopping", "cm", lambda: p.flat(stop + 0.5, p.end("t")) * 100.0)
    aboard(m, r, "Gunship")


@measures("player-stairs-sprint")
def player_stairs_sprint(m, r):
    p = r.player
    down, back = r.when("Player", "Move=1"), r.when("Player", "Face=0")
    m("lower floor height", "m", lambda: p.min("y"))
    m("time down the stairs", "s", lambda: p.cross("y", -2.5, down) - down)
    m("time back up the stairs", "s", lambda: p.cross("y", -0.1, back, rising=True) - back)
    m("jump under the hatch: apex", "m", lambda: r.landing(0)["apex"])
    m("jump under the hatch: air time", "s", lambda: r.landing(0)["air"])
    aboard(m, r, "Gunship")


def nth(found, i, what):
    if i >= len(found):
        raise MetricError(f"only {len(found)} {what}")
    return found[i]


def walk_off(m, r, vehicle):
    moves = lambda: [e["t"] for e in r.events if e["vehicle"] == "Player" and e["event"] == "Move=1"]
    off = lambda: r.said(r"stepped off")
    black = lambda: r.said(r"black (?P<after>-?[\d.]+)s after stepping off")
    boarded = lambda: r.said(r"boarded (?P<off>-?[\d.]+) m from its BoardPoint after falling (?P<fall>-?[\d.]+) m")
    clear = lambda: r.said(r"clear (?P<after>-?[\d.]+)s after stepping off and (?P<off>-?[\d.]+) m from the BoardPoint")
    m("times stepped off", "count", lambda: len(off()))
    for i, walk in enumerate(("walk", "sprint")):
        m(f"{walk}: time to the edge", "s", lambda: nth(off(), i, "step-offs")["t"] - nth(moves(), i, "walks"))
        m(f"{walk}: black after stepping off", "s", lambda: nth(black(), i, "blackouts")["after"])
        m(f"{walk}: fall before boarding back", "m", lambda: nth(boarded(), i, "boardings")["fall"])
        m(f"{walk}: boarded back from the BoardPoint", "m", lambda: nth(boarded(), i, "boardings")["off"])
        m(f"{walk}: clear after stepping off", "s", lambda: nth(clear(), i, "fade-ins")["after"])
    aboard(m, r, vehicle)


@measures("player-walk-off-wagon")
def player_walk_off_wagon(m, r):
    walk_off(m, r, "Wagon")


@measures("player-walk-off-skiff")
def player_walk_off_skiff(m, r):
    walk_off(m, r, "Skiff")


def repairs(m, r, count):
    started = lambda: r.said(r"repairing (?P<part>.+) from (?P<health>-?[\d.]+)% at the (?P<station>.+)")
    done = lambda: r.said(r"repaired (?P<part>.+) to (?P<health>-?[\d.]+)% in (?P<took>-?[\d.]+)s")
    m("parts repaired", "count", lambda: len(done()))
    m("repairs finished", "count", lambda: len(r.said(r"repair finished")))
    m("refused repairs", "count", lambda: len(r.said(r"(no station at|nothing to repair at the) .+")))
    for i, label in enumerate(("first", "second", "third", "fourth")[:count]):
        m(f"{label} repair: health at the start", "%", lambda: nth(started(), i, "repairs started")["health"])
        m(f"{label} repair: health at the end", "%", lambda: nth(done(), i, "repairs done")["health"])
        m(f"{label} repair: time", "s", lambda: nth(done(), i, "repairs done")["took"])


@measures("player-repair-wagon")
def player_repair_wagon(m, r):
    w = r["Wagon"]
    repairs(m, r, 2)
    m("Wagon max roll", "deg", lambda: w.peak("roll"))
    m("Wagon height at the end", "m", lambda: w.end("y"))
    aboard(m, r, "Wagon")


@measures("player-repair-skiff")
def player_repair_skiff(m, r):
    k = r["Skiff"]
    repairs(m, r, 2)
    m("Skiff max roll", "deg", lambda: k.peak("roll"))
    m("Skiff height lost", "m", lambda: k.start("y") - k.min("y"))
    m("Skiff height at the end", "m", lambda: k.end("y"))
    aboard(m, r, "Skiff")


@measures("gunships-broadside")
def gunships_broadside(m, r):
    s = r["Shooter"]
    wreck = r.when("Target", "Damage=")
    landed = lambda: r.tagged("Shooter", "landed ")
    on_target = lambda: [e for e in landed() if e["other"].startswith("Target")]
    shot = lambda kind: [e for e in on_target() if kind in e["event"]][0]
    m("shots that hit the Target", "count", lambda: len(on_target()))
    m("shots refused", "count", lambda: len(r.tagged("Shooter", "refused")))
    m("iron ball impact speed", "m/s", lambda: shot("IronBall")["relativeSpeed"])
    m("arc bolt impact speed", "m/s", lambda: shot("ArcBolt")["relativeSpeed"])
    m("lobbed shot flight time", "s", lambda: [e for e in landed() if e["other"] == "Ground"][0]["flight"])
    m("Target hull left before the wreck", "hp", lambda: [e for e in r.tagged("Target", "damage=") if e["other"] == "Hull" and e["t"] < wreck][-1]["left"])
    m("Shooter pushed by recoil", "m", lambda: s.flat(s.start("t"), s.end("t")))
    m("Shooter turned by recoil", "deg", lambda: s.end("heading") - s.start("heading"))
    m("Target wrecked", "count", lambda: len(r.tagged("Target", "wrecked")))


@measures("part-looks")
def part_looks(m, r):
    w, k = r["Wagon"], r["Skiff"]
    m("look changes", "count", lambda: sum(1 for e in r.events if e["event"].startswith("look=")))
    m("Wagon max roll on a broken wheel", "deg", lambda: w.peak("roll"))
    m("Wagon hull hits on the ground", "count", lambda: len(r.contacts("Wagon", "Ground")))
    m("Wagon height at the end", "m", lambda: w.end("y"))
    m("Skiff max roll", "deg", lambda: k.peak("roll"))
    m("Skiff height lost", "m", lambda: k.start("y") - k.min("y"))
    m("Skiff height at the end", "m", lambda: k.end("y"))


def pressed(r, key):
    return [e["t"] for e in r.events if e["vehicle"] == "Player" and re.fullmatch(rf"Press=[\d.]+@{key}", e["event"])]


def on(event, vehicle):
    if event["other"] != vehicle:
        raise MetricError(f"on {event['other'] or 'nothing'}, not {vehicle}")
    return event


def landing_of(r, vehicle, shot):
    for hit in r.tagged(vehicle, "landed "):
        if abs(hit["t"] - hit["flight"] - shot["t"]) < 0.06:
            return hit
    raise MetricError(f"no landing for {vehicle}'s shot at {shot['t']} s")


def bearing_off_beam(track, shot, hit, beam):
    dx, dz = float(hit["x"]) - float(shot["x"]), float(hit["z"]) - float(shot["z"])
    off = math.degrees(math.atan2(dx, dz)) - track.at("heading", shot["t"]) - beam
    return (off + 180.0) % 360.0 - 180.0


@measures("player-stations")
def player_stations(m, r):
    g, p = r["Gunship"], r.player
    hurt = r.when("Gunship", "Damage=")
    taken = lambda: r.said(r"at the (?P<station>.+)")
    left = lambda: r.said(r"left the (?P<station>.+)")
    let_go = lambda: nth(left(), 0, "stations left")["t"]
    walk = lambda: nth([t for t in pressed(r, "W") if t > let_go()], 0, "walks after letting go")
    hoists = lambda: [e for e in r.said(r"sail went from (?P<start>-?[\d.]+)% to (?P<end>-?[\d.]+)% in (?P<took>-?[\d.]+)s", who="Gunship")
                      if e["t"] > nth(taken(), 1, "stations taken")["t"]]
    shots = lambda: r.tagged("Gunship", "fired")
    before = lambda: g.mean("yawRate", hurt - 1.0, hurt)
    after = lambda: g.mean("yawRate", hurt + 2.5, hurt + 3.5)
    m("stations taken", "count", lambda: len(taken()))
    m("stations left", "count", lambda: len(left()))
    m("takeoffs", "count", lambda: len(r.tagged("Player", "takeoff")))
    m("throttle steps", "count", lambda: len(r.tagged("Gunship", "throttle")))
    m("notch at the end", "count", lambda: r.tagged("Gunship", "throttle")[-1]["notch"])
    m("turn rate before the helm damage", "deg/s", before)
    m("turn rate after the helm damage", "deg/s", after)
    m("turn rate kept after the helm damage", "%", lambda: after() / before() * 100.0)
    m("climb rate on Space", "m/s", lambda: g.max("vy", nth(pressed(r, "Space"), 0, "Space presses"), let_go()))
    m("turn rate 2 s after letting go", "deg/s", lambda: g.at("yawRate", let_go() + 2.0))
    m("climb rate 2 s after letting go", "m/s", lambda: g.at("vy", let_go() + 2.0))
    m("speed 2 s after letting go", "m/s", lambda: g.at("speed", let_go() + 2.0))
    m("walking speed after letting go", "m/s", lambda: p.mean("speed", walk() + 0.2, walk() + 0.9))
    for i, label in enumerate(("W for 1 s from furled", "W for 2 s from half", "S for 1 s from full")):
        m(f"sail after {label}", "%", lambda: nth(hoists(), i, "hoists")["end"])
        m(f"sail moving after {label}", "s", lambda: nth(hoists(), i, "hoists")["took"])
    for i, label in enumerate(("up and right", "down and left")):
        m(f"shot aimed past {label}: traverse", "deg", lambda: nth(shots(), i, "shots")["traverse"])
        m(f"shot aimed past {label}: elevation", "deg", lambda: nth(shots(), i, "shots")["elevation"])
        m(f"shot aimed past {label}: view off the gun", "deg", lambda: p.at("yaw", nth(shots(), i, "shots")["t"]) - 90.0)
    aboard(m, r, "Gunship")


@measures("player-board")
def player_board(m, r):
    boarded = lambda: [e for e in r.said(r"boarded (?P<off>-?[\d.]+) m from its BoardPoint") if e["t"] > 0.1]
    back = lambda: r.said(r"boarded (?P<off>-?[\d.]+) m from its BoardPoint after falling (?P<fall>-?[\d.]+) m")
    off = lambda: r.said(r"stepped off")
    walk = lambda: nth([e["t"] for e in r.events if e["vehicle"] == "Player" and e["event"] == "Move=1"], 0, "walks")
    m("boardings by command", "count", lambda: len(boarded()))
    m("boarded Next: from its BoardPoint", "m", lambda: on(nth(boarded(), 0, "boardings"), "Next")["off"])
    m("boarded Home: from its BoardPoint", "m", lambda: on(nth(boarded(), 1, "boardings"), "Home")["off"])
    m("times stepped off", "count", lambda: len(off()))
    m("time to step across onto Next", "s", lambda: on(nth(off(), 0, "step-offs"), "Home")["t"] - walk())
    m("feet off Home's centre line when stepping off", "m", lambda: float(nth(off(), 0, "step-offs")["x"]))
    m("takeoffs", "count", lambda: len(r.tagged("Player", "takeoff")))
    m("fall stepping across", "m", lambda: nth(back(), 0, "boardings back")["fall"])
    m("boarded back on Home: from its BoardPoint", "m", lambda: on(nth(back(), 0, "boardings back"), "Home")["off"])
    aboard(m, r, "Home")


@measures("cannon-arcs")
def cannon_arcs(m, r):
    for name in ("Arc", "Free"):
        k = r[name]
        shots = lambda: r.tagged(name, "fired")
        m(f"{name} shots fired", "count", lambda: len(shots()))
        for i, label in enumerate(("level", "aimed past the right", "aimed past the left")):
            shot = lambda: nth(shots(), i, "shots")
            m(f"{name} {label}: traverse", "deg", lambda: shot()["traverse"])
            m(f"{name} {label}: elevation", "deg", lambda: shot()["elevation"])
            m(f"{name} {label}: bearing off the beam", "deg", lambda: bearing_off_beam(k, shot(), landing_of(r, name, shot()), 270.0))


@measures("warwagon-broadside")
def warwagon_broadside(m, r):
    for name in ("Moving", "Parked"):
        w = r[name]
        shot = lambda: nth(r.tagged(name, "fired"), 0, "shots")
        hit = lambda: landing_of(r, name, shot())
        m(f"{name} speed at the shot", "m/s", lambda: w.at("speed", shot()["t"]))
        m(f"{name} flight time", "s", lambda: hit()["flight"])
        m(f"{name} range", "m", lambda: math.hypot(float(hit()["x"]) - float(shot()["x"]), float(hit()["z"]) - float(shot()["z"])))
        m(f"{name} landing ahead of the muzzle", "m", lambda: float(hit()["z"]) - float(shot()["z"]))
    p, v = r["Parked"], r["Moving"]
    fired = lambda: nth(r.tagged("Parked", "fired"), 0, "shots")["t"]
    m("Parked shoved by the recoil", "cm", lambda: p.flat(fired(), p.end("t")) * 100.0)
    m("Parked max roll after the shot", "deg", lambda: p.peak("roll", fired()))
    m("Moving heading change after the shot", "deg", lambda: v.end("heading") - v.at("heading", fired()))


@measures("wagon-damaged")
def wagon_damaged(m, r):
    s, e = r["Sound"], r["HurtEngine"]
    power, turn = r.when("Sound", "Notch=6"), r.when("Sound", "Rudder=1")
    m("HurtEngine top speed", "m/s", lambda: e.max("speed"))
    m("Sound time to 5 m/s", "s", lambda: s.cross("speed", 5.0, power, rising=True) - power)
    m("HurtEngine time to 5 m/s", "s", lambda: e.cross("speed", 5.0, power, rising=True) - power)
    radius = lambda w: w.mean("ground", w.end("t") - 4.0, w.end("t")) / math.radians(abs(w.mean("yawRate", w.end("t") - 4.0, w.end("t"))))
    h = r["HurtHelm"]
    m("HurtHelm turn radius", "m", lambda: radius(h))
    m("HurtHelm turn radius against Sound's", "%", lambda: radius(h) / radius(s) * 100.0)
    m("HurtHelm max roll in the turn", "deg", lambda: h.peak("roll", turn))


@measures("skiff-damaged")
def skiff_damaged(m, r):
    s, h, e = r["Sound"], r["HurtHelm"], r["HurtEngine"]
    end = h.end("t")
    rate = lambda k: k.mean("yawRate", end - 4.0, end)
    m("HurtEngine speed 10 s after the damage", "m/s", lambda: e.at("speed", r.when("HurtEngine", "Damage=") + 10.0))
    m("HurtEngine speed at the end", "m/s", lambda: e.end("speed"))
    m("HurtHelm turn rate", "deg/s", lambda: rate(h))
    m("HurtHelm share of Sound's turn rate", "%", lambda: rate(h) / rate(s) * 100.0)
    m("HurtHelm speed in the turn", "m/s", lambda: h.mean("speed", end - 4.0, end))


@measures("skiff-torn-sail")
def skiff_torn_sail(m, r):
    s, t = r["Sound"], r["Torn"]
    m("Torn speed after 5 s", "m/s", lambda: t.at("speed", 5.0))
    m("Torn speed after 15 s", "m/s", lambda: t.at("speed", 15.0))
    m("Torn share of Sound's speed after 5 s", "%", lambda: t.at("speed", 5.0) / s.at("speed", 5.0) * 100.0)


def floor(unit, value):
    return max(FLOOR.get(unit, 0.0), RELATIVE.get(unit, 0.0) * abs(value))


def native(path):
    match = re.match(r"^/([a-zA-Z])/(.*)$", path)
    return f"{match.group(1).upper()}:/{match.group(2)}" if match and os.name == "nt" else path


def groups():
    lines = {}
    with open(os.path.join(HERE, "run.sh"), encoding="utf-8") as script:
        for line in script:
            match = re.match(r'^([A-Z]+)="(.*)"', line)
            if match:
                lines[match.group(1)] = match.group(2)
    order = re.findall(r"\$([A-Z]+)", lines.get("ALL", ""))
    lists = {name.lower(): lines.get(name, "").split() for name in order}
    lists["all"] = [scenario for name in order for scenario in lists[name.lower()]]
    return lists


def scenario_list(names, baseline):
    lists = groups()
    wanted = []
    for name in names or lists["all"] + list(baseline["scenarios"]):
        for each in lists.get(name, [name]):
            if each not in wanted:
                wanted.append(each)
    return wanted


def load(path):
    if not os.path.exists(path):
        return {"scenarios": {}}
    with open(path, encoding="utf-8") as file:
        return json.load(file)


def save(path, baseline):
    order = scenario_list([], baseline)
    baseline["scenarios"] = {name: baseline["scenarios"][name] for name in order if name in baseline["scenarios"]}
    with open(path, "w", encoding="utf-8", newline="\n") as file:
        json.dump(baseline, file, indent=2)
        file.write("\n")


def stamp():
    try:
        commit = subprocess.run(["git", "-C", REPO, "rev-parse", "--short", "HEAD"], capture_output=True, text=True).stdout.strip()
    except OSError:
        commit = "unknown"
    return f"{commit or 'unknown'} {datetime.date.today().isoformat()}"


def text(value, signed=False):
    if value is None:
        return "n/a"
    digits = 0 if abs(value) >= 1000 else 1 if abs(value) >= 100 else 2
    return f"{value:+.{digits}f}" if signed else f"{value:.{digits}f}"


def compare(names, results, baseline):
    counts = defaultdict(int)
    drifting = []
    print(f"{'scenario':<22} {'metric':<46} {'baseline':>9} {'now':>9} {'delta':>9} {'tol':>7}")
    for name in names:
        known = baseline["scenarios"].get(name, {}).get("metrics", {})
        base = os.path.join(results, name)
        if not os.path.exists(base + ".samples.csv"):
            print(f"{name:<22} {'(no results)':<46} {'':>9} {'':>9} {'':>9} {'':>7}  MISSING")
            counts["MISSING"] += 1
            continue
        found = measure(name, Run(base))
        if STOPPED in found:
            print(f"{name:<22} measuring stopped early: {found.pop(STOPPED)[2]}")
        for label, entry in known.items():
            value, _, reason = found.get(label, (None, entry["unit"], "not measured"))
            delta = None if value is None else value - entry["value"]
            status = "OK" if delta is not None and abs(delta) <= entry["tol"] + 1e-9 else "DRIFT"
            counts[status] += 1
            if status == "DRIFT" and name not in drifting:
                drifting.append(name)
            note = f"  ({reason})" if reason else ""
            print(f"{name:<22} {label + ' (' + entry['unit'] + ')':<46} {text(entry['value']):>9} {text(value):>9} {text(delta, True) if delta is not None else '':>9} {text(entry['tol']):>7}  {status}{note}")
        for label, (value, unit, reason) in found.items():
            if label not in known:
                counts["NEW"] += 1
                note = f"  ({reason})" if reason else ""
                print(f"{name:<22} {label + ' (' + unit + ')':<46} {'':>9} {text(value):>9} {'':>9} {'':>7}  NEW{note}")
    print()
    print(", ".join(f"{counts[k]} {k}" for k in ("OK", "DRIFT", "MISSING", "NEW")))
    if drifting:
        print("drift in: " + " ".join(drifting))
    if counts["NEW"]:
        print("NEW metrics aren't checked until recorded: compare.py <scenario> --record")
    return 1 if counts["DRIFT"] or counts["MISSING"] else 0


def record(names, results, baseline):
    for name in names:
        base = os.path.join(results, name)
        if not os.path.exists(base + ".samples.csv"):
            print(f"{name}: no results, left as it was")
            continue
        old = baseline["scenarios"].get(name, {}).get("metrics", {})
        metrics = {}
        for label, (value, unit, reason) in measure(name, Run(base)).items():
            if value is None:
                print(f"{name}: {label} left out ({reason})")
                continue
            entry = old.get(label)
            tol = max(entry["tol"], floor(unit, value)) if entry else floor(unit, value)
            metrics[label] = {"value": round(value, 4), "unit": unit, "tol": round(tol, 4), "range": entry["range"] if entry else 0.0}
            if entry is None:
                print(f"{name}: {label} = {text(value)} {unit} (new)")
            elif round(value, 4) != entry["value"]:
                print(f"{name}: {label} {text(entry['value'])} -> {text(value)} {unit}")
        for label in old:
            if label not in metrics:
                print(f"{name}: {label} dropped")
        baseline["scenarios"][name] = {"recorded": stamp(), "metrics": metrics}


def noise(names, folders, baseline):
    for name in names:
        bases = [os.path.join(folder, name) for folder in folders]
        if not all(os.path.exists(base + ".samples.csv") for base in bases):
            print(f"{name}: missing from some runs, left as it was")
            continue
        runs = [measure(name, Run(base)) for base in bases]
        metrics = {}
        for label, (_, unit, _) in runs[0].items():
            values = [run.get(label, (None,))[0] for run in runs]
            if any(value is None for value in values):
                print(f"{name}: {label} left out (not measured in every run)")
                continue
            spread = max(values) - min(values)
            value = statistics.median(values)
            tol = max(floor(unit, value), NOISE_MARGIN * spread)
            metrics[label] = {"value": round(value, 4), "unit": unit, "tol": round(tol, 4), "range": round(spread, 4)}
            if spread > 0:
                print(f"{name}: {label} varies by {text(spread)} {unit} over {len(runs)} runs")
        baseline["scenarios"][name] = {"recorded": f"{stamp()}, {len(runs)} runs", "metrics": metrics}


def main():
    parser = argparse.ArgumentParser(description="Measure scenario results and compare them with baseline.json.")
    parser.add_argument("scenarios", nargs="*", help="scenario names or groups (ground, air, collisions, all); default: all and every scenario in the baseline")
    parser.add_argument("--results", default=os.path.join(native(os.environ.get("BOAT_LAB") or os.path.join(os.path.expanduser("~"), "BoatGameLab")), "Results"),
                        help="folder with <scenario>.samples.csv and .events.csv (default: $BOAT_LAB/Results, else ~/BoatGameLab/Results)")
    parser.add_argument("--baseline", default=BASELINE)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--record", action="store_true", help="write the results into the baseline as the new values, keeping each tolerance")
    mode.add_argument("--noise", nargs="+", metavar="FOLDER", help="record from several runs of the same code: value is the median, tolerance is the larger of the unit floor and 3x the run-to-run range")
    args = parser.parse_args()

    baseline = load(args.baseline)
    names = scenario_list(args.scenarios, baseline)
    if args.noise:
        noise(names, [native(folder) for folder in args.noise], baseline)
    elif args.record:
        record(names, native(args.results), baseline)
    else:
        return compare(names, native(args.results), baseline)
    save(args.baseline, baseline)
    print(f"baseline written to {args.baseline}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

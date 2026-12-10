import csv
import os
import sys
from collections import defaultdict

base = sys.argv[1]
every = float(sys.argv[2]) if len(sys.argv) > 2 else 1.0
samples = list(csv.DictReader(open(base + ".samples.csv", newline="")))
events = list(csv.DictReader(open(base + ".events.csv", newline="")))
name = base.replace("\\", "/").split("/")[-1]


def num(rows, key):
    return [float(r[key]) for r in rows if r[key] != ""]


print(f"== {name}")
by_vehicle = defaultdict(list)
for row in samples:
    by_vehicle[row["vehicle"]].append(row)

for vehicle, rows in by_vehicle.items():
    first, last = rows[0], rows[-1]
    speed, pitch, roll, y = num(rows, "speed"), num(rows, "pitch"), num(rows, "roll"), num(rows, "y")
    print(f"{vehicle}: ({first['x']}, {first['y']}, {first['z']}) -> ({last['x']}, {last['y']}, {last['z']})  yaw {first['yaw']} -> {last['yaw']}  mass {last['mass']}")
    print(f"  speed {min(speed):.1f}..{max(speed):.1f} end {speed[-1]:.1f} | pitch {min(pitch):.1f}..{max(pitch):.1f} | roll {min(roll):.1f}..{max(roll):.1f} | y {min(y):.2f}..{max(y):.2f}")
    altitude = num(rows, "altitude")
    if altitude:
        lift = num(rows, "lift")
        print(f"  altitude {min(altitude):.2f}..{max(altitude):.2f} end {altitude[-1]:.2f} | lift share {min(lift):.2f}..{max(lift):.2f}")
    print("     t      y   speed     vy  pitch   roll  grnd    alt  lift  thrust")
    next_t = 0.0
    for r in rows:
        t = float(r["t"])
        if t + 1e-6 < next_t:
            continue
        next_t = t + every
        print(f"  {t:5.1f} {float(r['y']):6.2f} {float(r['speed']):6.2f} {float(r['vy']):6.2f} {float(r['pitch']):6.1f} {float(r['roll']):6.1f} {r['grounded']:>5} {r['altitude']:>6} {r['lift']:>5} {r['thrust']:>7}")

if events:
    print("events:")
    for e in events:
        print(f"  {float(e['t']):6.2f} {e['vehicle']:<8} {e['event']:<24} {e['other']:<10} rel {e['relativeSpeed']:>7} impulse {e['impulse']:>9}")

player_file = base + ".player.csv"
if os.path.exists(player_file):
    rows = list(csv.DictReader(open(player_file, newline="")))
    speed = num(rows, "speed")
    print(f"Player, in its vehicle's space: top speed {max(speed):.2f} m/s")
    drift, still = 0.0, None
    for r in rows:
        if r["grounded"] == "1" and float(r["speed"]) < 1e-3:
            p = (float(r["x"]), float(r["z"]))
            still = still or p
            drift = max(drift, ((p[0] - still[0]) ** 2 + (p[1] - still[1]) ** 2) ** 0.5)
        else:
            still = None
    print(f"  standing drift {drift * 100:.1f} cm")
    print("     t  on          x      y      z  speed     vy  grnd")
    next_t = 0.0
    for r in rows:
        t = float(r["t"])
        if t + 1e-6 < next_t:
            continue
        next_t = t + every
        print(f"  {t:5.1f}  {r['on']:<8} {float(r['x']):6.2f} {float(r['y']):6.2f} {float(r['z']):6.2f} {float(r['speed']):6.2f} {float(r['vy']):6.2f} {r['grounded']:>5}")

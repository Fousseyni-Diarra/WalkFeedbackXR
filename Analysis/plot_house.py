"""Trace le trajet d'une séance faite dans la maison (scène House), vu du dessus.

Utilisation :
    python plot_house.py                 -> prend la séance « maison » la plus récente de SessionLogs/
    python plot_house.py chemin.csv      -> un fichier précis
    python plot_house.py --no-show       -> enregistre l'image sans ouvrir de fenêtre

Produit une image *_plan.png à côté du CSV :
  - le plan de la maison, avec le trajet coloré selon la zone de vitesse ;
  - une croix à chaque contact avec un meuble ou un mur ;
  - à droite, le temps passé et la vitesse moyenne dans chaque pièce.
"""
import sys

import matplotlib.pyplot as plt

from plot_speed import LOG_DIR, load  # on réutilise la lecture du CSV
from pathlib import Path

# Couleurs des zones de vitesse (les mêmes idées que dans Unity).
ZONE_COLORS = {"Ok": "#2ca02c", "Warning": "#ff9900", "Bad": "#d62728", "Stopped": "#7f8fb0"}
ZONE_LABELS = {"Ok": "dans la plage", "Warning": "proche de la plage", "Bad": "hors plage", "Stopped": "arrêt"}

# Pièces de la scène House : nom -> (x min, x max, z min, z max), en mètres.
ROOMS = {
    "Entrée": (-1, 1, 0, 10),
    "Salon": (-5, -1, 0, 5.5),
    "Cuisine": (-5, -1, 5.5, 10),
    "Chambre": (1, 5, 4.5, 10),
    "Salle de bain": (1, 5, 0, 4.5),
}


def is_house(path):
    """Une séance « maison » a la colonne room remplie."""
    try:
        samples, _ = load(path)
    except (KeyError, ValueError, TypeError):
        return False
    return any(s.get("room") for s in samples)


def find_csv(args):
    files = [a for a in args if not a.startswith("--")]
    if files:
        return Path(files[0])
    for path in sorted(LOG_DIR.glob("walk_*.csv"), key=lambda p: p.stat().st_mtime, reverse=True):
        if is_house(path):
            return path
    sys.exit("Aucune séance dans la maison trouvée. Lance d'abord la scène House dans Unity.")


def room_stats(samples):
    """Temps (s) et distance (m) par pièce, additionnés entre deux mesures successives."""
    stats = {}
    for a, b in zip(samples, samples[1:]):
        time, dist = stats.get(a["room"], (0.0, 0.0))
        stats[a["room"]] = (time + b["time_s"] - a["time_s"], dist + b["distance_m"] - a["distance_m"])
    return stats


def plot(path, show=True):
    samples, events = load(path)
    if not any(s.get("room") for s in samples):
        sys.exit("Ce fichier ne vient pas de la maison : utilise plot_speed.py.")

    # On garde seulement la séance, du départ à l'arrivée.
    t0 = next((e["time_s"] for e in events if e["event"] == "start"), samples[0]["time_s"])
    t1 = next((e["time_s"] for e in events if e["event"] == "finish"), samples[-1]["time_s"])
    walk = [s for s in samples if t0 <= s["time_s"] <= t1]
    contacts = [e for e in events if e["event"].startswith("contact:") and t0 <= e["time_s"] <= t1]

    fig, (ax, ax2) = plt.subplots(1, 2, figsize=(13, 7.5), gridspec_kw={"width_ratios": [3, 2]})
    level = walk[0].get("level")  # absent des anciennes séances
    fig.suptitle(f"WalkFeedback XR — trajet dans la maison{f', niveau {level}' if level else ''} ({path.name})")

    # Plan des pièces
    for name, (x0, x1, z0, z1) in ROOMS.items():
        ax.add_patch(plt.Rectangle((x0, z0), x1 - x0, z1 - z0, facecolor="#f4f1ea", edgecolor="#444", lw=2))
        ax.text(x0 + 0.15, z1 - 0.15, name, va="top", fontsize=9, color="#444")

    # Trajet : un petit segment entre deux mesures, coloré selon la zone
    for a, b in zip(walk, walk[1:]):
        ax.plot([a["x"], b["x"]], [a["z"], b["z"]], color=ZONE_COLORS[a["zone"]], lw=3, solid_capstyle="round")
    for zone, color in ZONE_COLORS.items():
        ax.plot([], [], color=color, lw=3, label=ZONE_LABELS[zone])
    ax.plot(walk[0]["x"], walk[0]["z"], "o", color="blue", ms=9, label="départ")
    ax.plot(walk[-1]["x"], walk[-1]["z"], "s", color="blue", ms=9, label="fin")
    for i, c in enumerate(contacts):
        ax.plot(c["x"], c["z"], "X", color="black", ms=11, label="contact" if i == 0 else None)
        ax.annotate(c["event"].split(":", 1)[1], (c["x"], c["z"]), xytext=(8, -12),
                    textcoords="offset points", fontsize=9)
    ax.set_aspect("equal")
    ax.set_xlim(-5.4, 5.4)
    ax.set_ylim(-3, 10.4)
    ax.set_xlabel("x (m)")
    ax.set_ylabel("z (m)")
    ax.legend(loc="lower right", fontsize=8)

    # Temps et vitesse moyenne par pièce
    stats = room_stats(walk)
    names = [n for n in list(ROOMS) + ["Dehors"] if n in stats]
    times = [stats[n][0] for n in names]
    bars = ax2.barh(names, times, color="#4c78a8")
    ax2.bar_label(bars, [f"{t:.1f} s  ({stats[n][1] / t:.2f} m/s)" for n, t in zip(names, times)], padding=4)
    ax2.invert_yaxis()
    ax2.set_xlim(0, max(times) * 1.5)
    ax2.set_xlabel("Temps passé (s) et vitesse moyenne")
    ax2.set_title(f"{t1 - t0:.1f} s au total, {len(contacts)} contact(s)")
    ax2.spines[["top", "right"]].set_visible(False)

    fig.tight_layout()
    out = path.with_name(path.stem + "_plan.png")
    fig.savefig(out, dpi=120)
    print(f"Image enregistrée : {out}")
    for n in names:
        print(f"  {n} : {stats[n][0]:.1f} s, {stats[n][1]:.1f} m")
    if show:
        plt.show()


if __name__ == "__main__":
    plot(find_csv(sys.argv[1:]), show="--no-show" not in sys.argv)

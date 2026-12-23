"""Analyse des pas d'une séance WalkFeedback XR (couloir ou maison).

Utilisation :
    python plot_gait.py                 -> prend la séance avec des pas la plus récente
    python plot_gait.py chemin.csv      -> un fichier précis
    python plot_gait.py --no-show       -> enregistre l'image sans ouvrir de fenêtre

Produit une image *_pas.png à côté du CSV : la cadence et la longueur de chaque pas,
et un bilan (nombre de pas, moyennes, irrégularité du rythme).
"""
import sys
from pathlib import Path
from statistics import mean, pstdev

import matplotlib.pyplot as plt

from plot_speed import LOG_DIR, load  # on réutilise la lecture du CSV

MAX_INTERVAL = 1.5  # au-delà (s), la personne s'est arrêtée : ce n'est pas la durée d'un pas


def find_csv(args):
    files = [a for a in args if not a.startswith("--")]
    if files:
        return Path(files[0])
    for path in sorted(LOG_DIR.glob("walk_*.csv"), key=lambda p: p.stat().st_mtime, reverse=True):
        if ",step," in path.read_text(encoding="utf-8"):
            return path
    sys.exit("Aucune séance avec des pas. Lance d'abord une séance dans Unity.")


def step_table(events):
    """Pour chaque pas : l'instant, la durée (s) et la longueur (m), entre le départ et l'arrivée."""
    t0 = next((e["time_s"] for e in events if e["event"] == "start"), 0)
    t1 = next((e["time_s"] for e in events if e["event"] == "finish"), float("inf"))
    steps = [e for e in events if e["event"] == "step" and t0 <= e["time_s"] <= t1]
    table = []
    for a, b in zip(steps, steps[1:]):
        duration = b["time_s"] - a["time_s"]
        if duration <= MAX_INTERVAL:
            table.append((b["time_s"], duration, b["distance_m"] - a["distance_m"]))
    return len(steps), table


def plot(path, show=True):
    _, events = load(path)
    count, table = step_table(events)
    if len(table) < 2:
        sys.exit("Pas assez de pas dans ce fichier.")
    times = [t for t, _, _ in table]
    durations = [d for _, d, _ in table]
    lengths = [l for _, _, l in table]
    variability = 100 * pstdev(durations) / mean(durations)

    fig, (ax1, ax2) = plt.subplots(2, 1, figsize=(11, 7), sharex=True)
    fig.suptitle(f"WalkFeedback XR — analyse des pas ({path.name})")
    ax1.plot(times, [60 / d for d in durations], "o-", color="#4c78a8", ms=5)
    ax1.set_ylabel("Cadence (pas/min)")
    ax2.plot(times, lengths, "o-", color="#e07b39", ms=5)
    ax2.set_ylabel("Longueur du pas (m)")
    ax2.set_xlabel("Temps (s)")
    for ax in (ax1, ax2):
        ax.set_ylim(bottom=0)
        ax.grid(alpha=0.3)

    lines = [
        f"Pas : {count}",
        f"Cadence moyenne : {60 / mean(durations):.0f} pas/min (arrêts exclus)",
        f"Longueur moyenne : {mean(lengths):.2f} m",
        f"Irrégularité du rythme : {variability:.0f} %",
    ]
    ax1.text(0.01, 0.05, "\n".join(lines), transform=ax1.transAxes, va="bottom", fontsize=9,
             bbox=dict(boxstyle="round", facecolor="white", alpha=0.85))
    fig.tight_layout()
    out = path.with_name(path.stem + "_pas.png")
    fig.savefig(out, dpi=120)
    print(f"Image enregistrée : {out}")
    print("\n".join(lines))
    if show:
        plt.show()


if __name__ == "__main__":
    plot(find_csv(sys.argv[1:]), show="--no-show" not in sys.argv)

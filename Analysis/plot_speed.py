"""Étape 9 — Trace la vitesse de marche d'une séance WalkFeedback XR.

Utilisation :
    python plot_speed.py                 -> prend le CSV le plus récent de SessionLogs/
    python plot_speed.py chemin.csv      -> un fichier précis
    python plot_speed.py --no-show       -> enregistre l'image sans ouvrir de fenêtre

Produit une image PNG à côté du CSV :
  - en haut : la vitesse dans le temps, la plage cible (vert) et la marge (orange),
    les obstacles (vert = franchi, rouge = touché), le départ et l'arrivée ;
  - en bas : la distance parcourue ;
  - un encadré avec le bilan de la séance.
"""
import csv
import sys
from pathlib import Path

import matplotlib.pyplot as plt

LOG_DIR = Path(__file__).resolve().parent.parent / "SessionLogs"


def find_csv(args):
    """Renvoie le fichier donné en argument, sinon le plus récent de SessionLogs."""
    files = [a for a in args if not a.startswith("--")]
    if files:
        return Path(files[0])
    candidates = sorted(LOG_DIR.glob("walk_*.csv"), key=lambda p: p.stat().st_mtime)
    if not candidates:
        sys.exit(f"Aucun CSV trouvé dans {LOG_DIR}. Lance d'abord une séance dans Unity.")
    return candidates[-1]


def load(path):
    """Lit le CSV : les lignes de mesure et les lignes d'événement."""
    samples, events = [], []
    with open(path, newline="", encoding="utf-8") as f:
        for row in csv.DictReader(f):
            row["time_s"] = float(row["time_s"])
            for key in ("x", "y", "z", "speed_mps", "raw_speed_mps", "distance_m",
                        "target_min", "target_max", "margin"):
                row[key] = float(row[key])
            if row["event"]:
                events.append(row)
            else:
                samples.append(row)
    return samples, events


def summary(samples, events):
    """Calcule le bilan entre la ligne de départ et la ligne d'arrivée."""
    start = next((e for e in events if e["event"] == "start"), None)
    finish = next((e for e in events if e["event"] == "finish"), None)
    if start is None:
        return "Séance non commencée (ligne de départ non franchie)."
    t0 = start["time_s"]
    t1 = finish["time_s"] if finish else samples[-1]["time_s"]
    walk = [s for s in samples if t0 <= s["time_s"] <= t1]
    duration = t1 - t0
    distance = (finish or walk[-1])["distance_m"] - start["distance_m"]
    in_range = sum(1 for s in walk if s["zone"] == "Ok")
    obstacles = [e["event"].split(":") for e in events if e["event"].startswith("obstacle:")]
    touched = sum(1 for o in obstacles if o[2] == "touche")
    lines = [
        f"Durée : {duration:.1f} s" + ("" if finish else " (non terminée)"),
        f"Distance : {distance:.1f} m",
        f"Vitesse moyenne : {distance / duration:.2f} m/s" if duration > 0 else "",
        f"Dans la plage cible : {100 * in_range / max(len(walk), 1):.0f} % du temps",
        f"Obstacles : {len(obstacles) - touched} franchis, {touched} touchés",
    ]
    return "\n".join(l for l in lines if l)


def plot(path, show=True):
    samples, events = load(path)
    if not samples:
        sys.exit("Le fichier ne contient aucune mesure.")
    t = [s["time_s"] for s in samples]
    lo, hi, margin = samples[0]["target_min"], samples[0]["target_max"], samples[0]["margin"]

    fig, (ax1, ax2) = plt.subplots(2, 1, figsize=(11, 7), sharex=True,
                                   gridspec_kw={"height_ratios": [3, 1]})
    fig.suptitle(f"WalkFeedback XR — {path.name}")

    # Plage cible et marges
    ax1.axhspan(lo - margin, lo, color="orange", alpha=0.15, label="Marge (orange)")
    ax1.axhspan(hi, hi + margin, color="orange", alpha=0.15)
    ax1.axhspan(lo, hi, color="green", alpha=0.15, label=f"Plage cible {lo:.1f}–{hi:.1f} m/s")

    # Vitesses
    ax1.plot(t, [s["raw_speed_mps"] for s in samples], color="grey", alpha=0.4, lw=0.8, label="Vitesse brute")
    ax1.plot(t, [s["speed_mps"] for s in samples], color="black", lw=2, label="Vitesse lissée")

    # Événements
    for e in events:
        name = e["event"]
        if name in ("start", "finish"):
            ax1.axvline(e["time_s"], color="blue", ls="--", lw=1)
            ax1.text(e["time_s"], 0.05, " départ" if name == "start" else " arrivée",
                     color="blue", va="bottom", rotation=90)
        elif name.startswith("obstacle:"):
            _, label, result = name.split(":")
            color = "red" if result == "touche" else "green"
            ax1.axvline(e["time_s"], color=color, lw=1.5)
            ax1.text(e["time_s"], 0.05, f" {label}\n {'touché' if result == 'touche' else 'franchi'}",
                     color=color, fontsize=8, va="bottom")

    ax1.set_ylabel("Vitesse (m/s)")
    ax1.set_ylim(bottom=0)
    ax1.legend(loc="upper right", fontsize=8)
    ax1.text(0.01, 0.97, summary(samples, events), transform=ax1.transAxes, va="top", fontsize=9,
             bbox=dict(boxstyle="round", facecolor="white", alpha=0.85))

    ax2.plot(t, [s["distance_m"] for s in samples], color="tab:blue")
    ax2.set_ylabel("Distance (m)")
    ax2.set_xlabel("Temps (s)")
    for ax in (ax1, ax2):
        ax.grid(alpha=0.3)

    fig.tight_layout()
    out = path.with_suffix(".png")
    fig.savefig(out, dpi=120)
    print(f"Image enregistrée : {out}")
    print(summary(samples, events))
    if show:
        plt.show()


if __name__ == "__main__":
    plot(find_csv(sys.argv[1:]), show="--no-show" not in sys.argv)

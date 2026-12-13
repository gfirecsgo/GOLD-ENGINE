#!/usr/bin/env python3
"""Grid/martingale basket simulator on real ticks. Backtest measurement only.

Opens a buy, adds a larger buy every --distance price drop, closes the
whole basket when bid reaches average entry + --take-profit. Reports net,
worst floating drawdown and deepest level reached, which is where grid
risk actually lives.
Usage: py grid_simulator.py ticks.csv [--distance 5] [--multiplier 2]
       [--take-profit 2] [--max-levels 10] [--lot 0.01]
"""
import argparse, csv, sys

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("ticks")
    ap.add_argument("--distance", type=float, default=5.0)
    ap.add_argument("--multiplier", type=float, default=2.0)
    ap.add_argument("--take-profit", type=float, default=2.0)
    ap.add_argument("--max-levels", type=int, default=10)
    ap.add_argument("--lot", type=float, default=0.01)
    ap.add_argument("--contract-size", type=float, default=100.0)
    args = ap.parse_args()

    positions = []  # (entry, lot)
    realized = 0.0
    worst_floating = 0.0
    max_levels = 0
    baskets = 0
    last_bid = None

    with open(args.ticks, newline="", encoding="utf-8") as fh:
        reader = csv.DictReader(fh)
        for row in reader:
            bid, ask = float(row["bid"]), float(row["ask"])
            last_bid = bid
            if not positions:
                positions.append((ask, args.lot))
                continue
            total_lot = sum(l for _, l in positions)
            avg = sum(e * l for e, l in positions) / total_lot
            floating = (bid - avg) * total_lot * args.contract_size
            worst_floating = min(worst_floating, floating)
            max_levels = max(max_levels, len(positions))
            if bid >= avg + args.take_profit:
                realized += floating
                baskets += 1
                positions = []
                continue
            lowest = min(e for e, _ in positions)
            if ask <= lowest - args.distance and len(positions) < args.max_levels:
                lot = round(args.lot * args.multiplier ** len(positions), 2)
                positions.append((ask, lot))

    open_floating = 0.0
    if positions and last_bid is not None:
        total_lot = sum(l for _, l in positions)
        avg = sum(e * l for e, l in positions) / total_lot
        open_floating = (last_bid - avg) * total_lot * args.contract_size
    print(f"baskets closed={baskets} realized={realized:.2f} USD")
    print(f"worst floating drawdown={worst_floating:.2f} USD max levels={max_levels}")
    print(f"open at end: {len(positions)} positions floating={open_floating:.2f} USD")
    print(f"net if closed at end={realized + open_floating:.2f} USD")

if __name__ == "__main__":
    main()

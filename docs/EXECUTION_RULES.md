# Execution Rules

## Current mode
**Simulation only. Live order routing does not exist in this version.**

## Lifecycle
1. Strategy emits an explained trade intent.
2. Risk engine approves or rejects it with a reason.
3. Simulation execution applies configured spread, slippage, commission, and fill assumptions.
4. Position manager updates simulated position state.
5. Audit log stores inputs, configuration version, rule identifiers, and outcome.

## Costurada
A stop event does not authorize an opposite trade. Wait for a new, independently valid opposite Fimathe setup. If any required confirmation is missing or ambiguous, do not reverse. Never increase size to recover a loss.

## Overnight
Any overnight simulation must model session closures, spread widening, swap, margin, gaps, and liquidity. No generic end-of-day close/hold rule should override the validated methodology.

## Live-trading gate
Live execution requires a separate explicit user authorization plus broker metadata validation, demo testing, reconciliation/failure testing, kill-switch review, credential handling, monitoring, and a final mode confirmation.

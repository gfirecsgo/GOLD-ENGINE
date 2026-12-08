# GOLD ENGINE

Advanced algorithmic trading research engine for XAUUSD (Gold), built with C#/.NET.

## Objectives
- Research and implement the Fimathe methodology, including its Costurada reversal concept.
- Connect to MetaTrader 5 through a properly validated StockSharp integration.
- Provide deterministic backtesting, paper simulation, risk controls, position management, and auditable decisions.
- Keep strategy rules explicit, testable, and traceable to validated source material.

## Safety status
**Research / simulation only. Live order execution is disabled and out of scope until explicitly authorized.** No real-account credentials or trading secrets belong in this repository.

## Current assumptions
- Instrument: XAUUSD.
- Broker/platform target: Hantec Markets via MetaTrader 5.
- Language/runtime: C# / .NET.
- Initial research timeframes H1/M15 are provisional and must be validated.
- Broker-specific contract size, tick value, volume limits, margin, sessions, fees, and swap must be read from the actual MT5 symbol specification; never hard-code assumed values.

## Repository map
- src/: application and domain projects.
- tests/: automated tests.
- docs/: strategy rulebook, architecture, risk, execution, and integration constraints.

## Development status
The solution includes separate Fimathe and Costurada engines, a risk guard, a simulation executor with conservative fill/exit assumptions, decision auditing, architecture-safety tests, a validating read-only MT5 market-data boundary, and deterministic historical-candle replay infrastructure.

Fimathe evaluation intentionally fails closed while exact entry rules remain unvalidated. The MT5 adapter currently provides a narrow transport contract and validation layer; it is **not** a live-connected MT5/StockSharp bridge. StockSharp package references and broker connectivity remain deferred until a market-data-only session can be independently verified. The connector must not expose transaction or order capabilities.

No profitable performance is claimed. Strategy fidelity is incomplete until ambiguous Fimathe rules are confirmed against the user's primary course materials and chart examples.

## Research documentation
- docs/FIMATHE_KNOWLEDGE_BASE.md: evidence and known methodology concepts.
- docs/FIMATHE_PUBLIC_RESEARCH.md: public-source research register.
- docs/FIMATHE_VERSION_MATRIX.md: separation of Classic CR/ZN, Cycle Theory, PCM M5, CA/C1/C2 and management families.
- docs/PCM_M5_XAUUSD_RESEARCH.md: preliminary PCM M5/XAUUSD evidence register, open questions and acceptance criteria.
- docs/PCM_M5_SOURCE_COMPARISON.md: distinction between creator material, independent XAUUSD examples, legacy CR/ZN lessons and third-party MT5 tools.
- docs/FIMATHE_CORE_AND_CYCLE_RESEARCH.md: evidence review of Classic CR/ZN, macro-to-micro, Cycle Theory, PCM M5, management and Costurada.
- docs/CYCLE_THEORY_TRANSCRIPT_REVIEW.md: detailed review of the creator-attributed Cycle Theory transcript and its separation from PCM M5 and Costurada.
- docs/PCM_M5_CREATOR_LESSON_REVIEW_QUEUE.md: creator PCM M5 lesson inventory, source-quality limits, prioritized review queue and acceptance criteria.
- docs/PCM_M5_CREATOR_DIRECT_VIDEO_LINKS.md: direct creator YouTube links for M5 channel size, four-candle timing, stop placement, Surfada and zero-to-zero; link discovery only, not validated rules.
- docs/PCM_OPENING_CHANNEL_TIME_SCOPE_RESEARCH.md: primary creator video on whether the four-candle PCM opening channel works all day; transcript/chart review remains pending.
- docs/THIRD_PARTY_PCM_IMPLEMENTATION_COMPARISON.md: records a third-party EA's PCM reset/re-entry claims and keeps them separate from unverified creator rules.
- docs/CREATOR_PCM_FOLLOWUP_LESSON_QUEUE.md: creator-channel lesson metadata prioritized for primary-source review; titles are leads, not rules.

## Build and test

    dotnet restore GOLD-ENGINE.slnx
    dotnet build GOLD-ENGINE.slnx -c Release
    dotnet test GOLD-ENGINE.slnx -c Release

GitHub Actions runs restore, build, and tests on branch pushes and pull requests. Step 14 is the current documentation research baseline; its CI passed. Steps 15–20 add source-review documentation only and do not change runtime behaviour.

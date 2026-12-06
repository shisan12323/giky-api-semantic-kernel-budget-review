# Saved media batch budget review for Semantic Kernel

This .NET Semantic Kernel plugin combines already-normalized USD rates from saved [Giky API](https://gikyapi.com/) media quotes into a planning review. Each input line represents one planned request and its quoted fee schedule. Seconds and images are billed as separate units. Optional input-image fees apply to reference images after that line's free allowance. The plugin preserves base and input fees as separate decimal totals.

Provide a JSON quote with currency USD, rate strings, units, durations, output counts and input-image fee rules. Provide the planning budget as a decimal USD string. The result reports the combined amount and how it compares with that budget. The caller must independently match the exact operation, duration, resolution and rate conditions in the saved catalog and refresh prices and availability before any real work.

Run the synthetic check with .NET 8 or later:

    dotnet restore
    dotnet run --no-restore

The fixture runs the real Semantic Kernel runtime without a model, provider or networking. It covers a 1.294000 USD exact cap, a one-millionth overage, separate input fees and an invalid currency. The plugin issues no live request and does not authorize, create or pay for generation. The [Giky API docs](https://gikyapi.com/docs/) describe current catalog and billing details.

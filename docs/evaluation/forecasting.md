# Forecasting evaluation: SSA vs seasonal naive

Generated 2026-10-14 by `tools/DataCast.Evaluation`. Each series is totalled per period, the last
periods (horizon, at most a quarter of the series) are held out, SSA is trained on the rest with its window chosen
on an inner validation split, and both forecasts are scored on the held-out periods. Seasonal naive repeats the
value from one season earlier (12 months, 7 days).

| Series | Frequency | Periods | Test periods | SSA window | MAPE SSA | MAPE naive | MAE SSA | MAE naive | RMSE SSA | RMSE naive | Better (MAPE) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Airline passengers | Monthly | 144 | 12 | 30 | 5.3 % | 10.0 % | 25.79 | 47.83 | 30.58 | 50.71 | SSA |
| Car sales (Quebec) | Monthly | 108 | 12 | 21 | 6.9 % | 10.8 % | 1,276 | 1,960 | 1,486 | 2,291 | SSA |
| Champagne sales | Monthly | 105 | 12 | 27 | 17.7 % | 7.0 % | 753 | 306 | 999 | 345 | Seasonal naive |
| Champagne sales, Kosovo format | Monthly | 105 | 12 | 27 | 17.7 % | 7.0 % | 9,314 | 3,789 | 12,352 | 4,269 | Seasonal naive |
| Kosovo exports (ASK) | Monthly | 104 | 12 | 12 | 18.1 % | 14.0 % | 16,077 | 13,162 | 17,832 | 15,249 | Seasonal naive |
| Kosovo imports (ASK) | Monthly | 104 | 12 | 20 | 7.6 % | 8.4 % | 42,747 | 52,349 | 55,407 | 62,062 | SSA |
| Kosovo electricity consumption (ASK) | Monthly | 55 | 6 | 14 | 5.5 % | 4.8 % | 26.79 | 21.47 | 33.42 | 22.39 | Seasonal naive |
| Kosovo thermal power production (ASK) | Monthly | 55 | 6 | 14 | 19.7 % | 20.1 % | 56.37 | 50.4 | 69.66 | 68.95 | SSA |
| Daily female births | Daily | 365 | 30 | 101 | 18.6 % | 18.2 % | 7.1 | 6.97 | 8.25 | 8.37 | Seasonal naive |

SSA has the lower MAPE on 4 of 9 series.

The Kosovo-format champagne file is the champagne series scaled by 12.37 and written with `;` and decimal commas;
its MAPE matches the original, which confirms the format handling does not change the result.

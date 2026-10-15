# Forecasting evaluation: SSA, seasonal naive and DataCast's choice

Generated 2026-10-15 by `tools/DataCast.Evaluation`. Each series is totalled per period and the last
periods (horizon, at most a quarter of the series) are held out as the test periods. SSA is trained on the rest, with
its window chosen on an inner validation split (the last periods of the training part). Seasonal naive repeats the
value from one season earlier (12 months, 7 days). DataCast compares both on the same validation split and forecasts
with the better one; the test periods play no part in that choice, so the DataCast column is an honest estimate.

| Series | Frequency | Periods | Test periods | SSA window | MAPE SSA | MAPE seasonal naive | Better on test | DataCast chose (validation) | MAPE DataCast |
|---|---|---|---|---|---|---|---|---|---|
| Airline passengers | Monthly | 144 | 12 | 30 | 5.3% | 10.0% | SSA | SSA | 5.3% |
| Car sales (Quebec) | Monthly | 108 | 12 | 21 | 6.9% | 10.8% | SSA | Seasonal naive | 10.8% |
| Champagne sales | Monthly | 105 | 12 | 27 | 17.7% | 7.0% | Seasonal naive | Seasonal naive | 7.0% |
| Champagne sales, Kosovo format | Monthly | 105 | 12 | 27 | 17.7% | 7.0% | Seasonal naive | Seasonal naive | 7.0% |
| Kosovo exports (ASK) | Monthly | 104 | 12 | 12 | 18.1% | 14.0% | Seasonal naive | Seasonal naive | 14.0% |
| Kosovo imports (ASK) | Monthly | 104 | 12 | 20 | 7.6% | 8.4% | SSA | SSA | 7.6% |
| Kosovo electricity consumption (ASK) | Monthly | 55 | 6 | 14 | 5.5% | 4.8% | Seasonal naive | Seasonal naive | 4.8% |
| Kosovo thermal power production (ASK) | Monthly | 55 | 6 | 14 | 19.7% | 20.1% | SSA | Seasonal naive | 20.1% |
| Daily female births | Daily | 365 | 30 | 101 | 18.6% | 18.2% | Seasonal naive | SSA | 18.6% |

- SSA alone has the lower test MAPE on 4 of 9 series.
- DataCast chose seasonal naive for 6 of 9 series; the validation choice matched the better method
  on the test periods for 6 of 9.
- DataCast's forecast is at least as accurate as seasonal naive on 8 of 9 series (SSA alone: 4).
- Average MAPE over the series: SSA alone 13.0%, seasonal naive 11.1%,
  DataCast 10.6%.

The Kosovo-format champagne file is the champagne series scaled by 12.37 and written with `;` and decimal commas;
its MAPE matches the original, which confirms the format handling does not change the result.

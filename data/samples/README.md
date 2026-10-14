# Sample datasets

Public datasets for testing DataCast and for the thesis evaluation. The CSV files are not committed; recreate them with:

```bash
powershell -ExecutionPolicy Bypass -File data/samples/download.ps1
```

Cite the original source of every dataset used in the thesis.

## Classification

| File | Rows | Format | Target | Source |
|---|---|---|---|---|
| `classification/telco-customer-churn.csv` | 7,043 | `,` | `Churn` (Yes/No) | IBM sample data, [IBM/telco-customer-churn-on-icp4d](https://github.com/IBM/telco-customer-churn-on-icp4d) |
| `classification/bank-marketing.csv` | 45,211 | `;`, quoted text | `y` (yes/no) | [UCI Bank Marketing](https://archive.ics.uci.edu/dataset/222/bank+marketing), Moro et al. (2014), CC BY 4.0 |

Notes: Telco has blank `TotalCharges` values (missing-value handling) and an ID column the agent should exclude. Bank Marketing is imbalanced (about 12% "yes"), and `duration` leaks the outcome, which is a good check for the agent's feature selection.

Example questions:
- Which customers are likely to leave? (Telco)
- What drives customers to cancel? (Telco, feature importance)
- Which clients will subscribe to a term deposit? (Bank)

## Regression

| File | Rows | Format | Target | Source |
|---|---|---|---|---|
| `regression/california-housing.csv` | 20,640 | `,` | `median_house_value` | Pace and Barry (1997), via [ageron/handson-ml2](https://github.com/ageron/handson-ml2) |
| `regression/wine-quality-red.csv` | 1,599 | `;` | `quality` (score 3-8) | [UCI Wine Quality](https://archive.ics.uci.edu/dataset/186/wine+quality), Cortez et al. (2009), CC BY 4.0 |

Notes: Housing has missing `total_bedrooms` values and one categorical column (`ocean_proximity`). Wine quality can also be treated as multiclass classification.

Example questions:
- What will a house in this area sell for? (Housing)
- Which factors affect house value the most? (Housing)
- What quality score will this wine get? (Wine)

## Forecasting

| File | Points | Frequency | Value | Source |
|---|---|---|---|---|
| `forecasting/airline-passengers.csv` | 144 | monthly | `Passengers` | Box and Jenkins (1976), via [jbrownlee/Datasets](https://github.com/jbrownlee/Datasets) |
| `forecasting/monthly-car-sales.csv` | 108 | monthly | `Sales` | Car sales in Quebec 1960-1968, via jbrownlee/Datasets |
| `forecasting/monthly-champagne-sales.csv` | 105 | monthly | `Sales` | Perrin Freres champagne sales 1964-1972, via jbrownlee/Datasets |
| `forecasting/daily-female-births.csv` | 365 | daily | `Births` | Daily female births in California 1959, via jbrownlee/Datasets |
| `forecasting/champagne-sales-kosovo-format.csv` | 105 | monthly | `Shitjet (EUR)` | Generated from the champagne data by `download.ps1` |

Notes: all monthly series have at least 2 yearly cycles, as SSA needs. The Kosovo-format file uses `;`, `dd.MM.yyyy` dates, `1.234,56` numbers and Albanian headers; its values are synthetic (units x 12.37) and exist only to test format detection.

## Excel files

| File | Rows | Case | Source | Layout notes |
|---|---|---|---|---|
| `forecasting/kosovo-trade-monthly.xlsx` | 104 months | Forecasting (exports, imports, trade balance) | [ASKdata](https://askdata.rks-gov.net), table `08_qarkullimi` | Title row, empty corner cell, `2026M08` periods, footnotes |
| `forecasting/kosovo-electricity-monthly.xlsx` | 55 months | Forecasting (production, imports, consumption) | ASKdata, table `Energy/tab01` | Wide: periods across the columns, rotated on upload |
| `classification/credit-card-default.xls` | 30,000 | Classification (`default payment next month`) | [UCI](https://archive.ics.uci.edu/dataset/350), Yeh and Lien (2009), CC BY 4.0 | Old `.xls`, two header rows (`X1..X23` above names) |
| `regression/energy-efficiency.xlsx` | 768 | Regression (`Y1` heating load, `Y2` cooling load) | [UCI](https://archive.ics.uci.edu/dataset/242), Tsanas and Xifara (2012), CC BY 4.0 | Two extra empty sheets |
| `regression/concrete-strength.xls` | 1,030 | Regression (compressive strength) | [UCI](https://archive.ics.uci.edu/dataset/165), Yeh (1998), CC BY 4.0 | Long header names |

The ASKdata files come straight from the PxWeb API as `.xlsx`, the same layout a user gets from the ASK website, so they test real Kosovo exports.

Example questions:
- Forecast passengers for the next 12 months.
- How many cars will we sell next quarter?
- Parashiko shitjet për 6 muajt e ardhshëm.

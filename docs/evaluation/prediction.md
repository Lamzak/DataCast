# Prediction evaluation: AutoML vs naive baseline

Generated 2026-10-15 by `tools/DataCast.Evaluation prediction` with a 60 s AutoML budget per case, on CPU.
Each case uses the same pipeline as the app: the profile picks the features (identifiers, constant and mostly
empty columns removed), AutoML trains on 80% of the rows, and every number below is measured on the other 20%.
The baseline is the most common class (classification) or the training mean (regression). Top factors are
permutation importance on the test rows.

The model beats the baseline on 10 of 10 cases.

## Classification

| Case | Type | Rows | Features | Best model | Accuracy | Baseline | Other | Top factors |
|---|---|---|---|---|---|---|---|---|
| Telco churn | Yes/no | 7,043 | 19 | FastTreeBinary | 81.6% | 74.2% | AUC 0.85, F1 59.4% | Contract 40.1%, tenure 18.1%, MonthlyCharges 9.7% |
| Bank marketing | Yes/no | 45,211 | 15 | FastTreeBinary | 89.3% | 88.5% | AUC 0.80, F1 35.3% | contact 28.8%, month 27.6%, day 8.8% |
| Credit card default | Yes/no | 30,000 | 23 | FastTreeBinary | 82.2% | 78.1% | AUC 0.78, F1 47.9% | PAY_0 51.2%, LIMIT_BAL 11.3%, BILL_AMT1 6.4% |
| Telco payment method | Category | 7,043 | 19 | FastTreeOva | 46.4% | 32.7% | macro accuracy 42.1% | MonthlyCharges 56.7%, TotalCharges 13.4%, OnlineSecurity 8.3% |
| California housing: ocean proximity | Category | 20,640 | 9 | LightGbmMulti | 98.5% | 44.0% | macro accuracy 97.9% | latitude 52.6%, longitude 46.3%, median_house_value 0.5% |
| Wine quality (as category) | Category | 1,599 | 11 | LightGbmMulti | 62.5% | 41.9% | macro accuracy 37.6% | density 18.0%, alcohol 17.5%, sulphates 16.6% |

## Regression

| Case | Rows | Features | Best model | R² | MAE | Baseline MAE | Error reduction | Top factors |
|---|---|---|---|---|---|---|---|---|
| California housing: house value | 20,640 | 9 | LightGbmRegression | 0.83 | 30,890 | 89,312 | 65.4% | latitude 38.8%, longitude 35.5%, total_rooms 11.4% |
| Wine quality (as score) | 1,599 | 11 | FastForestRegression | 0.38 | 0.47 | 0.66 | 28.3% | alcohol 60.7%, sulphates 23.6%, total sulfur dioxide 5.7% |
| Concrete strength | 1,030 | 8 | LightGbmRegression | 0.92 | 3.05 | 13.64 | 77.6% | Age (day) 32.2%, Cement (component 1)(kg in a m^3 mixture) 31.3%, Water  (component 4)(kg in a m^3 mixture) 13.3% |
| Energy efficiency: heating load | 768 | 8 | LightGbmRegression | 1.00 | 0.26 | 9.27 | 97.2% | X1 89.5%, X7 8.1%, X3 1.8% |

Bank marketing leaves out `duration` (known only after the call); energy efficiency leaves out `Y2` (the cooling
load, a second target).

## Algorithms compared

AutoML's validation score per algorithm, best first, with the number of runs (different settings) in brackets.
Validation data is part of the training rows, so these scores are not the test results above. AUC for yes/no,
micro accuracy for categories, R² for amounts. A negative R² means worse than always predicting the average,
which happens when an algorithm only got one or two early settings before the time budget ran out.

| Case | Algorithms tried | Best - worst |
|---|---|---|
| Telco churn | FastTreeBinary 0.85 (6), LbfgsLogisticRegressionBinary 0.83 (2), FastForestBinary 0.80 (2) | 0.05 |
| Bank marketing | FastTreeBinary 0.78 (29), LightGbmBinary 0.76 (5), LbfgsLogisticRegressionBinary 0.76 (6), FastForestBinary 0.73 (8), SdcaLogisticRegressionBinary 0.54 (1) | 0.24 |
| Credit card default | FastTreeBinary 0.79 (42), FastForestBinary 0.78 (45), LightGbmBinary 0.78 (15), LbfgsLogisticRegressionBinary 0.66 (35), SdcaLogisticRegressionBinary 0.63 (10) | 0.16 |
| Telco payment method | FastTreeOva 42.8% (3), FastForestOva 42.4% (2) | 0.00 |
| California housing: ocean proximity | LightGbmMulti 98.4% (7), FastTreeOva 94.8% (7), FastForestOva 80.9% (1), LbfgsLogisticRegressionOva 67.2% (2), LbfgsMaximumEntropyMulti 61.8% (3), SdcaLogisticRegressionOva 43.9% (1) | 0.54 |
| Wine quality (as category) | LightGbmMulti 65.9% (2), LbfgsMaximumEntropyMulti 63.5% (1), FastTreeOva 61.1% (3), LbfgsLogisticRegressionOva 59.5% (1), FastForestOva 58.7% (1), SdcaMaximumEntropyMulti 48.4% (1) | 0.17 |
| California housing: house value | LightGbmRegression 0.82 (11), FastForestRegression 0.78 (16), LbfgsPoissonRegressionRegression 0.52 (3), SdcaRegression 0.36 (3), FastTreeRegression -0.06 (3) | 0.89 |
| Wine quality (as score) | FastForestRegression 0.32 (23), LightGbmRegression 0.25 (2), SdcaRegression 0.21 (2), LbfgsPoissonRegressionRegression 0.19 (2), FastTreeRegression -28.17 (1) | 28.49 |
| Concrete strength | LightGbmRegression 0.94 (8), FastForestRegression 0.66 (3), SdcaRegression 0.64 (1), LbfgsPoissonRegressionRegression 0.53 (1), FastTreeRegression -1.63 (1) | 2.57 |
| Energy efficiency: heating load | LightGbmRegression 1.00 (7), FastForestRegression 0.95 (5), LbfgsPoissonRegressionRegression 0.93 (1), SdcaRegression 0.64 (1), FastTreeRegression -1.35 (1) | 2.35 |

Winning algorithm family per case: LightGbm 5, FastTree 4, FastForest 1. No single algorithm wins every case, which is
why DataCast lets AutoML compare them on each dataset instead of fixing one.

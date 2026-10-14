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
| Telco churn | Yes/no | 7,043 | 19 | FastForestBinary | 80.5% | 74.2% | AUC 0.83, F1 53.9% | Contract 63.7%, InternetService 14.8%, tenure 13.5% |
| Bank marketing | Yes/no | 45,211 | 15 | FastTreeBinary | 89.7% | 88.5% | AUC 0.78, F1 34.0% | contact 28.1%, month 21.4%, poutcome 15.9% |
| Credit card default | Yes/no | 30,000 | 23 | FastForestBinary | 82.5% | 78.1% | AUC 0.78, F1 48.2% | PAY_0 48.8%, PAY_2 15.3%, PAY_3 7.0% |
| Telco payment method | Category | 7,043 | 19 | Unknown | 45.8% | 32.7% | macro accuracy 41.8% | MonthlyCharges 58.4%, TotalCharges 15.6%, Contract 13.3% |
| California housing: ocean proximity | Category | 20,640 | 9 | Unknown | 97.9% | 44.0% | macro accuracy 97.1% | latitude 52.1%, longitude 45.9%, median_house_value 0.5% |
| Wine quality (as category) | Category | 1,599 | 11 | Unknown | 60.0% | 41.9% | macro accuracy 25.6% | alcohol 40.9%, total sulfur dioxide 25.6%, volatile acidity 10.8% |

## Regression

| Case | Rows | Features | Best model | R² | MAE | Baseline MAE | Error reduction | Top factors |
|---|---|---|---|---|---|---|---|---|
| California housing: house value | 20,640 | 9 | LightGbmRegression | 0.79 | 34,773 | 89,312 | 61.1% | latitude 39.6%, longitude 34.9%, total_rooms 12.5% |
| Wine quality (as score) | 1,599 | 11 | FastForestRegression | 0.36 | 0.5 | 0.66 | 23.9% | alcohol 62.5%, sulphates 25.8%, volatile acidity 11.8% |
| Concrete strength | 1,030 | 8 | LightGbmRegression | 0.71 | 7.47 | 13.64 | 45.2% | Age (day) 46.2%, Cement (component 1)(kg in a m^3 mixture) 29.4%, Water  (component 4)(kg in a m^3 mixture) 17.8% |
| Energy efficiency: heating load | 768 | 8 | LightGbmRegression | 0.98 | 1.08 | 9.27 | 88.4% | X1 88.9%, X7 8.9%, X3 2.3% |

Bank marketing leaves out `duration` (known only after the call); energy efficiency leaves out `Y2` (the cooling
load, a second target).

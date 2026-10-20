# Thesis sources (Harvard, Cite Them Right style)

Sources for *Zhvillimi i një Platforme Inteligjente për Analizën dhe Parashikimin e të Dhënave duke përdorur
Machine Learning dhe .NET*, grouped by the chapter where they are most useful. Format follows the template thesis
(ArtaAjvazi.docx): in text `(Autori, Viti)`, several sources `(OECD, 2026; World Bank, 2022)`, same author and year
with letters `(Microsoft, 2026a)`; reference list alphabetical, no numbering.

Status column: **V** = details checked online on 2026-10-20 (DOI or official page found); **K** = well-known source
written from memory, check the DOI/pages before submitting. Read at least the abstract and the part you cite of
every source; never cite something only from this list.

Reference-list patterns used in the template and below:
- Journal: Surname, I. and Surname, I. (Year) 'Title', *Journal*, vol(issue), pp. x–y. Available at: https://doi.org/... (Accessed: date).
- Conference: Surname, I. et al. (Year) 'Title', in *Proceedings name*. Place: Publisher, pp. x–y. Available at: ...
- Web page / docs: Organisation (Year) *Title*. Site. Available at: URL (Accessed: date).
- More than 3 authors: first author + "et al." in text; the faculty may want all authors in the list, check.

## Chapter 2.1 – Business analytics and the analytics levels (descriptive, predictive)

| St. | Reference | Use it for |
|---|---|---|
| V | Delen, D. and Ram, S. (2018) 'Research challenges and opportunities in business analytics', *Journal of Business Analytics*, 1(1), pp. 2–12. Available at: https://doi.org/10.1080/2573234X.2018.1507324 | Descriptive / predictive / prescriptive levels; frames the two app sections (Analizat, Parashikimet). |
| V | Wirth, R. and Hipp, J. (2000) 'CRISP-DM: Towards a standard process model for data mining', in *Proceedings of the 4th International Conference on the Practical Application of Knowledge Discovery and Data Mining*. London, pp. 29–39. | Standard data-mining process; DataCast automates its steps (data understanding, modelling, evaluation). Venue/pages: K. |
| V | Microsoft (2026a) *Create key influencers visualizations*. Microsoft Learn. Available at: https://learn.microsoft.com/en-us/power-bi/visuals/power-bi-visualization-influencers | Related work: Power BI comparison (thesis-notes, Contribution). |

## Chapter 2.2 – Machine learning and AutoML

| St. | Reference | Use it for |
|---|---|---|
| V | He, X., Zhao, K. and Chu, X. (2021) 'AutoML: A survey of the state-of-the-art', *Knowledge-Based Systems*, 212, 106622. Available at: https://doi.org/10.1016/j.knosys.2020.106622 | Definition and scope of AutoML. |
| K | Hutter, F., Kotthoff, L. and Vanschoren, J. (eds.) (2019) *Automated Machine Learning: Methods, Systems, Challenges*. Cham: Springer. Available at: https://doi.org/10.1007/978-3-030-05318-5 | Open-access AutoML book; hyperparameter search, model selection. |
| V | Ke, G. et al. (2017) 'LightGBM: A highly efficient gradient boosting decision tree', in *Advances in Neural Information Processing Systems 30 (NIPS 2017)*. Available at: https://proceedings.neurips.cc/paper/2017/file/6449f44a102fde848669bdd9eb6b76fa-Paper.pdf | LightGbm won 5/10 prediction cases. |
| K | Breiman, L. (2001) 'Random forests', *Machine Learning*, 45(1), pp. 5–32. Available at: https://doi.org/10.1023/A:1010933404324 | FastForest; origin of permutation importance. |
| V | Fisher, A., Rudin, C. and Dominici, F. (2019) 'All models are wrong, but many are useful: Learning a variable's importance by studying an entire class of prediction models simultaneously', *Journal of Machine Learning Research*, 20(177), pp. 1–81. Available at: https://www.jmlr.org/papers/v20/18-760.html | Permutation feature importance ("Çfarë ndikon më shumë"). |
| V | Kaufman, S., Rosset, S., Perlich, C. and Stitelman, O. (2012) 'Leakage in data mining: Formulation, detection, and avoidance', *ACM Transactions on Knowledge Discovery from Data*, 6(4), article 15. Available at: https://doi.org/10.1145/2382577.2382579 | Target leakage (total predicted from its own parts); refusing dates as inputs. |

## Chapter 2.3 – Time series forecasting

| St. | Reference | Use it for |
|---|---|---|
| K | Hyndman, R.J. and Athanasopoulos, G. (2021) *Forecasting: Principles and Practice*. 3rd edn. Melbourne: OTexts. Available at: https://otexts.com/fpp3/ | Seasonal naive baseline, train/test split, MAE, MAPE. Free online. |
| V | Hyndman, R.J. and Koehler, A.B. (2006) 'Another look at measures of forecast accuracy', *International Journal of Forecasting*, 22(4), pp. 679–688. Available at: https://doi.org/10.1016/j.ijforecast.2006.03.001 | Why MAPE has limits; justifies comparing against a naive method. |
| V | Makridakis, S., Spiliotis, E. and Assimakopoulos, V. (2020) 'The M4 Competition: 100,000 time series and 61 forecasting methods', *International Journal of Forecasting*, 36(1), pp. 54–74. Available at: https://doi.org/10.1016/j.ijforecast.2019.04.014 | Simple methods are hard to beat; supports keeping seasonal naive as a choice. |
| V | Hassani, H. (2007) 'Singular spectrum analysis: Methodology and comparison', *Journal of Data Science*, 5(2), pp. 239–257. Available at: https://mpra.ub.uni-muenchen.de/4991/ | What SSA is and how it forecasts. |
| K | Golyandina, N. and Zhigljavsky, A. (2013) *Singular Spectrum Analysis for Time Series*. Berlin: Springer (SpringerBriefs in Statistics). Available at: https://doi.org/10.1007/978-3-642-34913-3 | SSA theory, window length, limits. |

## Chapter 2.4 – ML.NET and .NET

| St. | Reference | Use it for |
|---|---|---|
| V | Ahmed, Z. et al. (2019) 'Machine learning at Microsoft with ML.NET', in *Proceedings of the 25th ACM SIGKDD International Conference on Knowledge Discovery & Data Mining*. New York: ACM, pp. 2448–2458. Available at: https://doi.org/10.1145/3292500.3330667 | The academic source for ML.NET. Pages: K (preprint arXiv:1905.05715). |
| V | Microsoft (2026b) *How to use the ML.NET Automated Machine Learning (AutoML) API*. Microsoft Learn. Available at: https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/how-to-use-the-automl-api | AutoML in ML.NET. |
| V | Microsoft (2026c) *TimeSeriesCatalog.ForecastBySsa method*. Microsoft Learn. Available at: https://learn.microsoft.com/en-us/dotnet/api/microsoft.ml.timeseriescatalog.forecastbyssa | SSA parameters (window, horizon). |
| V | Microsoft (2026d) *Tutorial: Forecast bike rental service demand with time series analysis and ML.NET*. Microsoft Learn. Available at: https://learn.microsoft.com/en-us/dotnet/machine-learning/tutorials/time-series-demand-forecasting | SSA forecasting example. |
| V | Microsoft (2026e) *Microsoft.Extensions.AI libraries*. Microsoft Learn. Available at: https://learn.microsoft.com/dotnet/ai/ai-extensions | `IChatClient`, swapping LLM providers. |
| K | Microsoft (2026f) *Interpret model predictions using Permutation Feature Importance*. Microsoft Learn. Available at: https://learn.microsoft.com/en-us/dotnet/machine-learning/how-to-guides/explain-machine-learning-model-permutation-feature-importance-ml-net | PFI in ML.NET. Check URL. |
| K | Microsoft (2026g) *ASP.NET Core Blazor render modes*. Microsoft Learn. Available at: https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes | Interactive Server; the template thesis already cites this. |
| K | Microsoft (2026h) *Common web application architectures*. Microsoft Learn. Available at: https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures | Clean Architecture layers (also in the template). |
| K | Martin, R.C. (2017) *Clean Architecture: A Craftsman's Guide to Software Structure and Design*. Boston: Prentice Hall. | Clean Architecture, dependency rule. |

## Chapter 2.5 – LLMs and AI agents for data analysis

| St. | Reference | Use it for |
|---|---|---|
| V | Cheng, L., Li, X. and Bing, L. (2023) 'Is GPT-4 a good data analyst?', in *Findings of the Association for Computational Linguistics: EMNLP 2023*. Singapore: ACL, pp. 9496–9514. Available at: https://doi.org/10.18653/v1/2023.findings-emnlp.637 | LLMs can do analysis but make errors; motivates "LLM plans, code computes". |
| V | Dibia, V. (2023) 'LIDA: A tool for automatic generation of grammar-agnostic visualizations and infographics using large language models', in *Proceedings of the 61st Annual Meeting of the ACL (Volume 3: System Demonstrations)*. Toronto: ACL, pp. 113–126. Available at: https://doi.org/10.18653/v1/2023.acl-demo.11 | Closest related system: summarise data, suggest goals (like DataCast's suggested questions). It runs generated code; DataCast does not. |
| V | Hong, S. et al. (2025) 'Data Interpreter: An LLM agent for data science', in *Findings of the Association for Computational Linguistics: ACL 2025*, pp. 19796–19821. Available at: https://doi.org/10.18653/v1/2025.findings-acl.1016 | Agent that plans and writes code; contrast with DataCast's validated JSON plan. |
| V | Fang, X. et al. (2024) 'Large language models (LLMs) on tabular data: Prediction, generation, and understanding – A survey', *Transactions on Machine Learning Research*. Available at: https://arxiv.org/abs/2402.17944 | Overview of LLMs on tables; why DataCast sends only the profile. |
| V | Huang, L. et al. (2025) 'A survey on hallucination in large language models: Principles, taxonomy, challenges, and open questions', *ACM Transactions on Information Systems*, 43(2), article 42. Available at: https://doi.org/10.1145/3703155 | Hallucination; basis for NumberGuard and the refusal check. Year/issue: K (online 2024, issue 2025), check the DOI page. |
| K | Ji, Z. et al. (2023) 'Survey of hallucination in natural language generation', *ACM Computing Surveys*, 55(12), article 248. Available at: https://doi.org/10.1145/3571730 | Second hallucination source. |
| V | Gemma Team (2025) *Gemma 3 technical report*. arXiv:2503.19786. Available at: https://arxiv.org/abs/2503.19786 | The local model family (gemma3:4b); multilingual support. |
| V | Mosqueira-Rey, E. et al. (2023) 'Human-in-the-loop machine learning: A state of the art', *Artificial Intelligence Review*, 56(4), pp. 3005–3054. Available at: https://doi.org/10.1007/s10462-022-10246-w | Plan confirmation dialog as human in the loop. |
| K | Ollama (2026) *Ollama documentation*. Available at: https://docs.ollama.com | Local vs cloud model hosting. |

## Chapter 2.6 – Albanian as a low-resource language

| St. | Reference | Use it for |
|---|---|---|
| V | Leka, E., Lamani, L., Aliti, A. and Hamzallari, K. (2024) 'Large language models (LLMs) output quality: Comparison between English and Albanian', in *ICT Innovations 2024 Web Proceedings*, 18, pp. 241–255. Available at: https://proceedings.ictinnovations.org/2024/paper/610/large-language-models-llms-output-quality-comparison-between-english-and-albanian | Direct evidence that LLM quality drops in Albanian. Key source for contribution 2. |
| V | Zaghouani, W., Aldous, K.K. and Fejzullaj, I. (2026) 'AlbanianLLMSafety: A safety evaluation dataset for large language models in Albanian', in *Proceedings of SIGUL 2026*, pp. 66–73. Available at: https://aclanthology.org/2026.sigul-1.7/ | Recent Albanian LLM work; shows the gap is recognised. |
| V | Gjylbegaj, V. (2026) 'Enhancing large language models for low-resource languages: Challenges and opportunities in Albanian translation – A case study of "The Power of Now"'. Singapore: Springer. Available at: https://link.springer.com/chapter/10.1007/978-981-95-0378-0_29 | Albanian translation errors (idioms, context). Book title: check the chapter page. |

## Chapter 2.7 / 6 – Privacy and data protection

| St. | Reference | Use it for |
|---|---|---|
| V | Republic of Kosovo (2019) *Law No. 06/L-082 on Protection of Personal Data*. Official Gazette of the Republic of Kosovo, No. 6, 25 February 2019. Available at: https://www.dataguidance.com/sites/default/files/law_no._06_l_-082_on_protection_of_personal_data_0.pdf | Privacy by design; transfers abroad (cloud LLM). Prefer the official gazette link (gzk.rks-gov.net) if you find it. |
| K | European Parliament and Council of the European Union (2016) *Regulation (EU) 2016/679 (General Data Protection Regulation)*. Official Journal of the European Union, L 119, pp. 1–88. Available at: https://eur-lex.europa.eu/eli/reg/2016/679/oj | GDPR, which the Kosovo law follows. |

## Chapter 5 – Evaluation methods

| St. | Reference | Use it for |
|---|---|---|
| K | Brooke, J. (1996) 'SUS: A "quick and dirty" usability scale', in Jordan, P.W. et al. (eds.) *Usability Evaluation in Industry*. London: Taylor & Francis, pp. 189–194. | System Usability Scale for the alpha test. |
| K | International Organization for Standardization (2018) *ISO 9241-11:2018 Ergonomics of human-system interaction – Part 11: Usability: Definitions and concepts*. Available at: https://www.iso.org/standard/63500.html | Usability definition (also in the template). |

## Still to find

- An official Kosovo source for the case study data: Agjencia e Statistikave të Kosovës (ASK) pages for the
  electricity and trade tables used (cite each table with its URL and access date).
- One or two sources on "citizen data scientist" / democratising analytics for SMEs (Gartner or an academic paper).
- A source on Kosovo/Western Balkans SME digitalisation (e.g. OECD *SME Policy Index: Western Balkans and Turkey*).
- Optionally a survey on LLM structured output / JSON plans and on LLM-based agents (e.g. Wang et al., 2024,
  *A survey on large language model based autonomous agents*, Frontiers of Computer Science).

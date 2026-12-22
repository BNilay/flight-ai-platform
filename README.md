
# FlightAI – Intelligent Flight Recommendation Platform

A machine learning-powered flight search and recommendation platform that combines personalized flight ranking, route prediction, customer segmentation, and simulated booking.

Developed as a Computer Engineering graduation project at Sakarya University.

## Project Overview

FlightAI aims to improve the flight search experience by analyzing historical customer behavior and generating personalized recommendations based on travel preferences.

The project integrates machine learning models and data-driven recommendation methods into a full-stack web application.

## Dataset

| Data | Size |
|---|---:|
| Flight offers | 400,153 |
| Synthetic customers | 15,000 |
| Flight searches | 107,673 |
| Purchase records | 91,685 |
| Cities | 15 |
| Directional routes | 130 |

Flight offers were extended with synthetic records, while customer behavior was generated through simulation.

## Machine Learning & Recommendation Methods

### Random Forest – Route Prediction

Predicts potential future travel routes using historical purchase behavior, route frequency, price preferences, cabin preferences, and travel patterns.

### Apriori – Association Rule Mining

Discovers associations between previously purchased routes to recommend new destinations.

### Content-Based Flight Ranking

Ranks eligible flight offers according to:

- Price and flight duration
- Historical spending preferences
- Cabin class preferences
- Airline preferences

### K-Means – Customer Segmentation

Groups customers based on purchasing behavior and travel characteristics to support personalized campaign recommendations.

## Machine Learning Workflow

1. Data collection and preprocessing
2. Exploratory data analysis
3. Synthetic customer behavior generation
4. Feature engineering
5. Model development
6. Temporal validation
7. Baseline comparison
8. Model evaluation
9. Backend integration

## Experimental Results

| Method | Evaluation Metric | Result | Baseline |
|---|---|---:|---:|
| Random Forest | Top-3 | 64.20% | 65.89% |
| Apriori | New-route Hit@3 | 62.07% | 61.78% |
| Content-Based Ranking | Top-3 | 86.42% | 83.88% |
| K-Means | Silhouette Score | 0.314 | — |

Results are obtained from synthetic-data experiments under different evaluation conditions and should not be directly compared across tasks.

Random Forest did not outperform the history-based baseline overall, while personalized flight ranking improved upon price-only ordering in the evaluated search sessions.

Detailed methodology and limitations are available in the [experiment reports](reports/).

## System Architecture

    React / Vite Frontend
             |
             v
    ASP.NET Core Web API
             |
             +---- Business & Recommendation Services
             |
             +---- Python Random Forest Service
             |
             v
    Entity Framework Core
             |
             v
         PostgreSQL

## Application Features

- Personalized flight recommendations
- Historical behavior analysis
- Route and date-based flight search
- Customer segmentation
- Segment-based campaigns
- Simulated flight booking and payment
- User authentication
- Role-based administration

## Technologies

### Machine Learning & Data Science

- Python
- Scikit-learn
- Pandas
- NumPy
- Jupyter Notebook
- Random Forest
- K-Means
- Association Rule Mining

### Software Development

- C#
- ASP.NET Core Web API
- React
- Vite
- PostgreSQL
- Entity Framework Core
- REST API
- Git

## Repository Structure

    flight-ai-platform/
    ├── notebooks/        # Data analysis and ML experiments
    ├── src/              # Python ML and recommendation components
    ├── backend/          # ASP.NET Core backend
    ├── frontend/         # React application
    ├── reports/          # Experimental results and documentation
    └── FlightAI.sln      # .NET solution

## Getting Started

Detailed setup and configuration instructions:

- [Backend setup](backend/README.md)
- [Random Forest training and integration](src/route_recommendation/README.md)
- [Machine learning notebooks](notebooks/)
- [Experiment reports](reports/)

The local application requires PostgreSQL configuration, prepared datasets, and trained model artifacts.

## Project Limitations

This is an academic prototype based on simulated customer behavior. The reported results do not establish real-world recommendation performance. The application does not process actual flight bookings or payments.

## Developer

**Belkıs Nilay Yılmaz**

Computer Engineering – Sakarya University

GitHub: [BNilay](https://github.com/BNilay)

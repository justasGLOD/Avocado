<div align="center">
  <img src="avocado-logo.png" width="100" alt="Avocado logo">

  # Avocado

  Retail Sales Analytics & Forecasting Dashboard

  ![Language](https://img.shields.io/badge/Language-C%23-blue)
  ![Platform](https://img.shields.io/badge/Platform-Windows-blue)
  ![Framework](https://img.shields.io/badge/Framework-WinForms-purple)
</div>

## Overview

Avocado is a Windows desktop application designed to automate
retail sales monitoring, employee performance analysis and
historical sales forecasting.

The application processes point-of-sale journal files and
transforms transaction records into actionable sales statistics.

## Features

### Daily Sales Dashboard
- Automatic journal refresh every three seconds.
- VAT-exclusive sales calculations.
- Average, highest and lowest receipt values.
- Refund tracking.
- Historical journal inspection.

### Monthly Performance
- Individual employee sales tracking.
- Configurable monthly targets.
- Remaining workday calculations.
- Progress monitoring.
- Manual reference figures.
- Illustrative payout calculations.

### Sales Forecasting
- 30-day sales predictions.
- Prior-year sales comparisons.
- Weighted historical weekday analysis.
- Employee-specific forecasting models.

### Data Management
- XML-based settings persistence.
- Journal parsing using regular expressions.
- Receipt deduplication in monthly analysis.
- Synthetic demonstration data generator.

## Technology Stack

- C#
- .NET Framework
- Windows Forms
- LINQ
- XML Serialization
- Regular Expressions
- PowerShell

## Project Structure

| File | Responsibility |
|---|---|
| Core.cs | Business logic, journal parsing and settings |
| Dashboard.cs | Dashboard interface and interactions |
| Forecast.cs | Historical analysis and forecasting |
| Visuals.cs | Custom graphical components |
| build.ps1 | Automated application compilation |
| Generate-DemoData.ps1 | Synthetic journal generation |

## Getting Started

### Requirements

- Windows
- Windows PowerShell
- .NET Framework C# compiler

### Installation

~~~powershell
git clone https://github.com/justasGLOD/Avocado.git
cd Avocado
.\build.ps1
.\Generate-DemoData.ps1
Start-Process .\bin\Avocado.exe
~~~

## Demonstration Data

The portfolio edition uses two fictional employees,
EmployeeA and EmployeeB.

The included PowerShell generator creates synthetic sales
journals, refunds and historical transaction records.

Settings and generated journals are stored separately under:

~~~
%LOCALAPPDATA%\AvocadoPortfolio\
~~~

No real workplace records are required.

## Limitations

Forecasts are statistical estimates based on historical
transactions, not guaranteed future sales. The application
does not determine future employee schedules.

## Project Objectives

- Automate repetitive business reporting.
- Transform unstructured transaction records into structured data.
- Demonstrate desktop application development.
- Apply historical data analysis to practical business problems.
- Provide a reproducible demonstration environment.

## Author

**Justas Glodenis**

GitHub: [justasGLOD](https://github.com/justasGLOD)

---
Built as a C# business automation and data analytics portfolio project.

# Overview

This repository contains a technical exercise that is to be used for reference during a technical interview.
Be prepared to discuss the exercise, the expected results and how you came by them.

## Tasks

1. Follow the instructions in [EXERCISE_1.md](EXERCISE_1.md).
1. Share the completed exercise back with the person who shared this link with you. (how, is up to you)

## Setup & Quick Start

```bash
# Start API (http://localhost:5000)
cd api && dotnet run

# Start UI (http://localhost:4200)
cd ui && npm install && ng serve
```

## Components

* **Stargate API**: .NET 8 REST API for astronaut career tracking.
* **Stargate UI**: Angular 21 app with standalone components and modern design.

## Testing

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage" --results-directory ./TestResults
```

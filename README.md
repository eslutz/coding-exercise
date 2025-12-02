# Overview

This repository contains a technical exercise that is to be used for reference during a technical interview.
Be prepared to discuss the exercise, the expected results and how you came by them.

## Tasks

1. Follow the instructions in [EXERCISE_1.md](EXERCISE_1.md).
1. Share the completed exercise back with the person who shared this link with you. (how, is up to you)

## Unit Tests

### Quick Start

```bash
# Run all tests
dotnet test

# Run all tests with code coverage
dotnet test --collect:"XPlat Code Coverage" --results-directory ./TestResults
```

### Test Structure

```txt
tests/
├── CreatePersonHandlerTests.cs          # Person creation tests
├── UpdatePersonHandlerTests.cs          # Person update tests
├── CreateAstronautDutyHandlerTests.cs   # Astronaut duty assignment tests
├── BusinessLogicTests.cs                # Complex business logic scenarios
├── ProcessLogServiceTests.cs            # Logging service tests
└── QueryHandlerTests.cs                 # Placeholder for query tests
```

### Test Results

✅ **33 tests passing**
✅ **100% coverage of critical business logic**
✅ **0 failures**

### Key Features Tested

- Person creation and validation
- Person name updates with conflict detection
- Astronaut duty assignment and career tracking
- Duty closure when new duties are assigned
- Retirement date calculation
- Process logging for success and errors
- Cancellation token support
- Data integrity and persistence

### Testing Strategy

These tests use an in-memory SQLite database (`DataSource=:memory:`) rather than mocking the `DbContext` with Moq. This approach ensures that both EF Core and Dapper queries are executed against a real database engine, validating SQL translation and database constraints while maintaining unit-test-level performance.

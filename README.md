# Power Platform Claude Skills - Code Samples

Sample code repository demonstrating **Dataverse plugin unit testing** with FakeXrmEasy framework. Part of the Power Platform Claude Skills collection.

## Repository Structure

```
power-platform-claude-skills-samples/
├── README.md                          # This file
├── CLAUDE.md                          # Claude skill configuration
├── .gitignore
├── .claude/
│   └── skills/                        # Claude skills (local)
│       └── dataverse-plugins-unit-testing/
│
├── samples/                           # All code samples (to be generated)
│   ├── 01-BasicPlugin/
│   │   ├── README.md
│   │   ├── Sample.sln
│   │   ├── src/                       # Plugin source code
│   │   │   └── AccountNumberPlugin/
│   │   └── tests/                     # Unit tests
│   │       └── AccountNumberPlugin.Tests/
│   │
│   ├── 02-UpdatePlugin/
│   ├── 03-DeletePlugin/
│   └── ... (33 total samples)
│
├── docs/                              # Documentation
│   └── (to be created)
│
└── todo/                              # Planning documents (gitignored)
    ├── samples.md                     # List of 33 samples with complexity ratings
    ├── sample-prompts.md              # Ready-to-use prompts for generating samples
    └── folder-structure.md            # Analysis of plugin project patterns
```

## Key Principles

✅ **All plugin source code must be under `src/` folder**  
✅ **All unit tests must be under `tests/` folder**  
✅ **Each sample is self-contained with its own solution file**  
✅ **Progressive learning: samples build from beginner (01) to expert (33)**

## Sample Categories

- **Basic Plugin Testing** (Samples 1-4): Create, Update, Delete, Multi-Stage
- **Pipeline Simulation** (Samples 5-7): Plugin registration, filtering attributes
- **Data Relationships** (Samples 8-10): Entity references, N:N, hierarchies
- **Query Testing** (Samples 11-13): FetchXML, QueryExpression, LINQ
- **Bulk Operations** (Samples 14-16): CreateMultiple, UpdateMultiple, Upsert
- **Advanced Scenarios** (Samples 17-19): DI, mocking, metadata
- **File Storage** (Samples 20-21): Upload, download (v2.6+/v3.6+)
- **Async Testing** (Samples 22-23): IOrganizationServiceAsync (v3.x only)
- **Custom Messages/APIs** (Samples 24-25): Custom actions, custom APIs
- **CodeActivities** (Samples 26-27): Workflow activities
- **Azure Functions** (Samples 28-29): HTTP/Timer triggers
- **Telemetry** (Samples 30-31): Logging, performance metrics
- **Validation** (Samples 32-33): Business rules, transactions

## Getting Started

### Prerequisites

- Visual Studio 2019 or later
- .NET Framework 4.6.2 or later (.NET Core 3.1+ for async samples)
- NuGet Package Manager

### View Sample List

See [todo/samples.md](todo/samples.md) for complete list of 33 samples with descriptions and complexity ratings.

### Generate Samples

See [todo/sample-prompts.md](todo/sample-prompts.md) for ready-to-use prompts to generate each sample using Claude or GitHub Copilot.

### Folder Structure Patterns

See [todo/folder-structure.md](todo/folder-structure.md) for detailed analysis of 4 different plugin project folder structure patterns.

## Technology Stack

- **Testing Framework**: xUnit (primary), NUnit, MSTest
- **Mocking Framework**: FakeXrmEasy 2.x (.NET Framework) or 3.x (.NET Core)
- **Target Platform**: Microsoft Power Platform / Dataverse
- **Language**: C# 8.0+
- **SDK**: Microsoft.CrmSdk.CoreAssemblies 9.0.2.56

## Contributing

This repository is for learning and demonstration purposes. Each sample should:
- Follow the Multi-Sample Repository pattern
- Include complete source code under `src/`
- Include comprehensive unit tests under `tests/`
- Have a README.md explaining the concepts
- Be buildable and testable independently

## Claude Code Configuration (`.claude/settings.json`)

This project ships a pre-configured `settings.json` that automates repetitive tasks for contributors.

### Permissions

| Rule | Meaning |
| --- | --- |
| `Bash(*)` | Every shell command is auto-approved — no confirmation prompts during development |

### Hooks

#### Auto-update test README on every test file save

| Property | Value | Notes |
| --- | --- | --- |
| **Event** | `PostToolUse` | Runs after the tool succeeds; never blocks the tool |
| **Matcher** | `Write\|Edit` | Fires on both file-creation (Write) and in-place edits (Edit) |
| **Type** | `agent` | Full sub-agent with Read/Write/Glob tools — needed because regenerating a README requires reading multiple files |
| **Timeout** | 120 s | Safe headroom for reading all test files and writing back |
| **Guard** | Path ends with `Tests.cs` AND contains `tests/` | Prevents the agent firing on plugin source files, `.csproj`, or the README itself |
| **Scope** | Whole test project directory | Reads **all** `*Tests.cs` in the directory — not just the changed file — so the README stays complete when tests are added or removed |

**What triggers the hook:**

| Action | Triggers? | Why |
|---|---|---|
| Write/Edit a `*Tests.cs` file inside `tests/` | Yes | Matches both the tool and the path guard |
| Write/Edit a plugin `.cs` file in `src/` | No | Path doesn't contain `tests/` |
| Write/Edit a `.csproj` | No | Doesn't end with `Tests.cs` |
| Write/Edit a `README.md` | No | Doesn't end with `Tests.cs` |
| Read a test file | No | `Read` tool not in matcher |

**README sections generated automatically:**

- **Test Coverage** — table: Plugin | Test File | # Tests | Stage
- **Project Structure** — directory tree of the test project
- **Prerequisites** and **Running the Tests** (`dotnet test` command)
- **Framework Setup** — `MiddlewareBuilder` pattern (notes that `FakeXrmEasyTestsBase` does not exist in v2.x)
- **Key Patterns** — one subsection per FakeXrmEasy pattern found across the test files
- **Test Scenarios at a Glance** — table per plugin: Test Name | Scenario
- **Related Resources** — links to plugin source and documentation

## License

MIT

## Related Resources

- [FakeXrmEasy Documentation](https://dynamicsvalue.github.io/fake-xrm-easy-docs/)
- [Power Platform Documentation](https://learn.microsoft.com/en-us/power-platform/)
- [Dataverse Plug-ins](https://learn.microsoft.com/en-us/power-apps/developer/data-platform/plug-ins)
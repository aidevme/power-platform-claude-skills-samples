# Basic Plugin Samples

This project contains four fundamental Dataverse plugin examples demonstrating core plugin development patterns and best practices. All plugins inherit from the `PluginBase` abstract class, providing consistent error handling, tracing, and context management.

## Overview

The BasicPluginSamples project demonstrates:
- ✅ Plugin registration on different messages (Create, Update, Delete)
- ✅ Multiple execution stages (PreValidation, PreOperation)
- ✅ Entity image handling (PreImage)
- ✅ Filtering attributes to optimize plugin execution
- ✅ Dependency injection pattern for testability
- ✅ Multi-stage execution with context.Stage switching
- ✅ Business validation and data enrichment patterns

**Project Details:**
- **Framework**: .NET Framework 4.6.2
- **SDK**: Microsoft.CrmSdk.CoreAssemblies 9.0.2.56
- **Namespace**: PluginSamples
- **Base Class**: PluginBase (provides ILocalPluginContext abstraction)

---

## Plugins

### 1. AccountNumberPlugin

**Purpose**: Automatically generates unique account numbers when new accounts are created.

**Registration Details:**
| Property | Value |
|----------|-------|
| **Entity** | `account` |
| **Message** | `Create` |
| **Stage** | PreOperation (20) |
| **Execution Mode** | Synchronous |
| **Filtering Attributes** | None |
| **Images** | None required |

**Behavior:**
- Fires when a new Account record is created
- Generates account number with format: `ACC-{GUID-first-8-chars}`
- Sets the `accountnumber` field on the Target entity
- Example: `ACC-A1B2C3D4`

**Key Code Pattern:**
```csharp
string accountNumber = $"ACC-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
entity["accountnumber"] = accountNumber;
```

**Registration Command (Plugin Registration Tool):**
```
Entity: account
Message: Create
Stage: PreOperation
Execution Mode: Synchronous
```

---

### 2. ContactStatusPlugin

**Purpose**: Tracks contact status changes and logs the reason for modification in a custom field.

**Registration Details:**
| Property | Value |
|----------|-------|
| **Entity** | `contact` |
| **Message** | `Update` |
| **Stage** | PreOperation (20) |
| **Execution Mode** | Synchronous |
| **Filtering Attributes** | `statuscode` ⚠️ **REQUIRED** |
| **Images** | PreImage (Alias: "PreImage", All Attributes) |

**Behavior:**
- Fires **only** when the `statuscode` field is updated (filtering attributes prevent infinite loops)
- Compares PreImage statuscode with Target statuscode to detect changes
- Sets `new_modifiedreason` field with text: "Status changed from {OldStatus} to {NewStatus}"
- Example: "Status changed from Active to Inactive"

**Key Code Pattern:**
```csharp
// Retrieve PreImage
Entity preImage = context.PreEntityImages.Contains("PreImage") 
    ? context.PreEntityImages["PreImage"] 
    : null;

// Compare statuscode values
OptionSetValue oldStatus = preImage.GetAttributeValue<OptionSetValue>("statuscode");
OptionSetValue newStatus = entity.GetAttributeValue<OptionSetValue>("statuscode");

if (oldStatus.Value != newStatus.Value)
{
    entity["new_modifiedreason"] = $"Status changed from {GetLabel(oldStatus.Value)} to {GetLabel(newStatus.Value)}";
}
```

**Registration Command (Plugin Registration Tool):**
```
Entity: contact
Message: Update
Stage: PreOperation
Execution Mode: Synchronous
Filtering Attributes: statuscode  ⚠️ CRITICAL - prevents infinite loops on autosave
PreImage: Alias="PreImage", Parameters=All Attributes
```

**⚠️ Important Notes:**
- **Always** define filtering attributes on Update messages to avoid triggering on autosave
- PreImage is **required** to access the old statuscode value
- Without filtering attributes, the plugin could trigger on every field update

---

### 3. OpportunityValidationPlugin

**Purpose**: Multi-stage plugin that validates opportunity data and calculates discounted values during creation.

**Registration Details:**
| Property | Value |
|----------|-------|
| **Entity** | `opportunity` |
| **Message** | `Create` |
| **Stages** | PreValidation (10) **AND** PreOperation (20) |
| **Execution Mode** | Synchronous |
| **Filtering Attributes** | None |
| **Images** | None required |

**Behavior:**

**Stage 1 - PreValidation (10):**
- Validates that `estimatedvalue` is greater than 0
- Throws `InvalidPluginExecutionException` if validation fails
- Runs **before** database transaction begins

**Stage 2 - PreOperation (20):**
- Calculates 10% discount on `estimatedvalue`
- Sets `new_actualvalue` = estimatedvalue × 0.90
- Sets `new_discountamount` = estimatedvalue × 0.10
- Runs **inside** database transaction

**Key Code Pattern:**
```csharp
protected override void ExecuteDataversePlugin(ILocalPluginContext localPluginContext)
{
    var context = localPluginContext.PluginExecutionContext;
    
    // Stage-based execution
    switch (context.Stage)
    {
        case 10: // PreValidation
            ExecutePreValidation(entity, localPluginContext);
            break;
            
        case 20: // PreOperation
            ExecutePreOperation(entity, localPluginContext);
            break;
    }
}

private void ExecutePreValidation(Entity opportunity, ILocalPluginContext context)
{
    Money estimatedValue = opportunity.GetAttributeValue<Money>("estimatedvalue");
    
    if (estimatedValue == null || estimatedValue.Value <= 0)
    {
        throw new InvalidPluginExecutionException(
            "Estimated value must be greater than 0.");
    }
}

private void ExecutePreOperation(Entity opportunity, ILocalPluginContext context)
{
    Money estimatedValue = opportunity.GetAttributeValue<Money>("estimatedvalue");
    
    if (estimatedValue != null && estimatedValue.Value > 0)
    {
        decimal actualValue = estimatedValue.Value * 0.90m; // 10% discount
        decimal discountAmount = estimatedValue.Value * 0.10m;
        
        opportunity["new_actualvalue"] = new Money(actualValue);
        opportunity["new_discountamount"] = new Money(discountAmount);
    }
}
```

**Registration Commands (Plugin Registration Tool):**

**Step 1 - PreValidation:**
```
Entity: opportunity
Message: Create
Stage: PreValidation (10)
Execution Mode: Synchronous
Rank: 1
```

**Step 2 - PreOperation:**
```
Entity: opportunity
Message: Create
Stage: PreOperation (20)
Execution Mode: Synchronous
Rank: 1
```

**⚠️ Important Notes:**
- Requires **two separate registrations** for the same plugin class
- PreValidation runs first (outside transaction) for fail-fast validation
- PreOperation runs second (inside transaction) for data manipulation
- Use `context.Stage` to differentiate execution logic

---

### 4. AccountDeletionPreventionPlugin

**Purpose**: Prevents account deletion if the account has related opportunity records, demonstrating the dependency injection pattern for testability.

**Registration Details:**
| Property | Value |
|----------|-------|
| **Entity** | `account` |
| **Message** | `Delete` |
| **Stage** | PreValidation (10) |
| **Execution Mode** | Synchronous |
| **Filtering Attributes** | None |
| **Images** | None required |

**Behavior:**
- Fires when an Account deletion is attempted
- Checks for related Opportunity records using `IOpportunityChecker` interface
- Throws `InvalidPluginExecutionException` if opportunities exist
- Allows deletion if no opportunities are found
- Uses dependency injection pattern with dual constructors

**Key Code Pattern:**

**Interface Definition:**
```csharp
public interface IOpportunityChecker
{
    bool HasOpportunities(IOrganizationService service, Guid accountId);
}
```

**Dual Constructor Pattern:**
```csharp
// Parameterized constructor for testing (DI)
public AccountDeletionPreventionPlugin(IOpportunityChecker checker) 
    : base(typeof(AccountDeletionPreventionPlugin))
{
    _checker = checker ?? throw new ArgumentNullException(nameof(checker));
}

// Parameterless constructor for Dataverse runtime
public AccountDeletionPreventionPlugin() 
    : this(new OpportunityChecker())
{
}
```

**Opportunity Check Logic:**
```csharp
// Delete message uses EntityReference instead of Entity
EntityReference entityRef = (EntityReference)context.InputParameters["Target"];

// Use injected checker
if (_checker.HasOpportunities(service, entityRef.Id))
{
    throw new InvalidPluginExecutionException(
        "Cannot delete this account because it has related opportunities. " +
        "Please close or reassign the opportunities before deleting the account.");
}
```

**Registration Command (Plugin Registration Tool):**
```
Entity: account
Message: Delete
Stage: PreValidation (10)
Execution Mode: Synchronous
```

**⚠️ Important Notes:**
- Delete message uses `EntityReference` in Target (not `Entity`)
- Dependency injection enables unit testing with mock `IOpportunityChecker`
- PreValidation stage prevents transaction from starting if validation fails
- User-friendly exception messages guide users on how to resolve the issue

---

## Project Structure

```
src/BasicPluginSamples/
├── BasicPluginSamples.sln          # Solution file
├── BasicPluginSamples.csproj       # Project file (.NET Framework 4.6.2)
├── PluginBase.cs                   # Abstract base class for all plugins
├── README.md                       # This file
└── Plugins/
    ├── AccountNumberPlugin.cs              # Sample 1: Auto-generate account numbers
    ├── ContactStatusPlugin.cs              # Sample 2: Track status changes with PreImage
    ├── OpportunityValidationPlugin.cs      # Sample 3: Multi-stage validation & calculation
    └── AccountDeletionPreventionPlugin.cs  # Sample 4: Delete prevention with DI
```

---

## Building the Project

### Prerequisites
- .NET Framework 4.6.2 or later
- Visual Studio 2019+ or VS Code with C# extension
- NuGet package: Microsoft.CrmSdk.CoreAssemblies 9.0.2.56

### Build Commands

**Using dotnet CLI:**
```powershell
cd src/BasicPluginSamples
dotnet build BasicPluginSamples.csproj
```

**Using Visual Studio:**
1. Open `BasicPluginSamples.sln`
2. Build → Build Solution (Ctrl+Shift+B)

**Output:**
- Assembly: `bin\Debug\net462\BasicPluginSamples.dll` (or `Release`)
- Size: ~16 KB

---

## Deployment

### Using Plugin Registration Tool

1. **Download Plugin Registration Tool** from NuGet:
   ```powershell
   nuget install Microsoft.CrmSdk.XrmTooling.PluginRegistrationTool
   ```

2. **Connect to your Dataverse environment**

3. **Register Assembly:**
   - Click "Register" → "Register New Assembly"
   - Select `BasicPluginSamples.dll`
   - Choose "Database" for isolation mode
   - Click "Register Selected Plugins"

4. **Register Steps** (follow registration details for each plugin above)

### Using PAC CLI

```powershell
# Authenticate
pac auth create --url https://yourorg.crm.dynamics.com

# Register plugin assembly
pac plugin push --assembly bin\Debug\net462\BasicPluginSamples.dll
```

---

## Testing

Unit tests for these plugins are located in `tests/BasicPluginTests/`:

- `AccountNumberPluginTests.cs` - Tests account number generation
- `ContactStatusPluginTests.cs` - Tests PreImage and status tracking
- `OpportunityValidationPluginTests.cs` - Tests multi-stage execution
- `AccountDeletionPreventionPluginTests.cs` - Tests DI pattern and mocking

**Run tests:**
```powershell
cd tests/BasicPluginTests
dotnet test
```

See [tests/BasicPluginTests/README.md](../../tests/BasicPluginTests/README.md) for detailed test documentation.

---

## Best Practices Demonstrated

### 1. **Use PluginBase Abstract Class**
All plugins inherit from `PluginBase` instead of implementing `IPlugin` directly:
- ✅ Consistent error handling with `InvalidPluginExecutionException`
- ✅ Automatic tracing with `ILocalPluginContext.Trace()`
- ✅ Cleaner code with `ExecuteDataversePlugin()` override
- ✅ Service factory abstraction

### 2. **Always Use Filtering Attributes on Update**
`ContactStatusPlugin` demonstrates this critical pattern:
- ✅ Register **only** on fields that trigger plugin logic
- ✅ Prevents infinite loops on autosave operations
- ✅ Improves performance by reducing unnecessary executions

### 3. **Stage Selection Matters**
- **PreValidation (10)**: Fast-fail validation, runs **before** transaction starts
  - Use for: Input validation, authorization checks, delete prevention
  - Example: `OpportunityValidationPlugin` (validation), `AccountDeletionPreventionPlugin`
- **PreOperation (20)**: Data manipulation, runs **inside** transaction
  - Use for: Setting default values, calculations, enrichment
  - Example: `AccountNumberPlugin`, `ContactStatusPlugin`, `OpportunityValidationPlugin` (calculation)
- **PostOperation (40)**: Create related records, external calls, runs **after** main operation
  - Use for: Creating child records, calling external APIs

### 4. **Use Entity Images Correctly**
`ContactStatusPlugin` shows PreImage usage:
- ✅ PreImage: Access field values **before** the update
- ✅ PostImage: Access field values **after** the update (including non-updated fields)
- ✅ Always configure image aliases in Plugin Registration Tool

### 5. **Dependency Injection for Testability**
`AccountDeletionPreventionPlugin` demonstrates DI pattern:
- ✅ Define interfaces for external dependencies (`IOpportunityChecker`)
- ✅ Dual constructors: parameterless for Dataverse, parameterized for tests
- ✅ Enables mocking in unit tests without hitting real Dataverse queries

### 6. **User-Friendly Error Messages**
All plugins throw exceptions with actionable messages:
```csharp
throw new InvalidPluginExecutionException(
    "Cannot delete this account because it has related opportunities. " +
    "Please close or reassign the opportunities before deleting the account.");
```

### 7. **Multi-Stage Execution**
`OpportunityValidationPlugin` shows how to handle multiple stages in one plugin:
```csharp
switch (context.Stage)
{
    case 10: // PreValidation
        ValidateBusinessRules();
        break;
    case 20: // PreOperation
        EnrichData();
        break;
}
```

---

## Common Scenarios Quick Reference

| Scenario | Plugin Example | Key Pattern |
|----------|----------------|-------------|
| Auto-generate field value on create | `AccountNumberPlugin` | PreOperation, set field in Target |
| Track field changes on update | `ContactStatusPlugin` | PreOperation + PreImage + FilteringAttributes |
| Validate before save | `OpportunityValidationPlugin` | PreValidation stage, throw exception |
| Calculate derived values | `OpportunityValidationPlugin` | PreOperation stage, modify Target |
| Prevent delete with validation | `AccountDeletionPreventionPlugin` | PreValidation + Delete message |
| Dependency injection pattern | `AccountDeletionPreventionPlugin` | Interface + dual constructors |
| Multi-stage logic | `OpportunityValidationPlugin` | context.Stage switch |

---

## Troubleshooting

### Plugin Not Firing
1. ✅ Verify plugin step is registered and **active**
2. ✅ Check filtering attributes match the fields being updated
3. ✅ Ensure execution mode is "Synchronous" for immediate execution
4. ✅ Verify user context has privileges to execute plugin logic

### Infinite Loop on Update
1. ✅ **Always** define filtering attributes on Update registrations
2. ✅ Avoid updating the same field that triggers the plugin
3. ✅ Check for circular plugin dependencies

### PreImage/PostImage Not Available
1. ✅ Verify image is configured in Plugin Registration Tool
2. ✅ Check image alias matches code (case-sensitive)
3. ✅ Ensure image attributes include required fields

### Debug Plugin Locally
1. Install Plugin Profiler from Plugin Registration Tool
2. Capture plugin execution context
3. Replay in Visual Studio with debugger attached

---

## Related Resources

- [Microsoft Dataverse Plugin Documentation](https://learn.microsoft.com/power-apps/developer/data-platform/plug-ins)
- [Plugin Registration Tool](https://learn.microsoft.com/power-apps/developer/data-platform/download-tools-nuget)
- [Best Practices for Plugin Development](https://learn.microsoft.com/power-apps/developer/data-platform/best-practices/business-logic/)
- [FakeXrmEasy Documentation](https://dynamicsvalue.github.io/fake-xrm-easy-docs/)

---

## License

This project is part of the Power Platform Claude Skills Samples repository. See repository root for license information.

---

## Contributing

Contributions are welcome! Please follow the repository's contribution guidelines.

For questions or issues, please open an issue in the GitHub repository.
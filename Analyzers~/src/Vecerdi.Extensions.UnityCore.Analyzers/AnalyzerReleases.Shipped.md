## Version 1.0.0

### New Rules

| Rule ID | Category | Severity | Notes                                                       |
|---------|----------|----------|-------------------------------------------------------------|
| VUC0001 | Usage    | Error    | Class must be partial to use [SubscribableProperty]         |
| VUC0002 | Usage    | Warning  | Field name is incompatible with property naming conventions |
| VUC0003 | Usage    | Warning  | Property name collision between fields                      |

### New Suppressions

| Rule ID | Suppressed ID | Justification                                    |
|---------|---------------|--------------------------------------------------|
| VUC0004 | CS4014        | MotionHandle instances do not need to be awaited |

## Version 1.1.0

### New Rules

| Rule ID | Category | Severity | Notes                                     |
|---------|----------|----------|-------------------------------------------|
| VUC0005 | Usage    | Warning  | Unsupported field type for [Subscribable] |

## Version 3.0.0

### Removed Suppressions

| Rule ID | Suppressed ID | Justification                                    |
|---------|---------------|--------------------------------------------------|
| VUC0004 | CS4014        | MotionHandle instances do not need to be awaited |


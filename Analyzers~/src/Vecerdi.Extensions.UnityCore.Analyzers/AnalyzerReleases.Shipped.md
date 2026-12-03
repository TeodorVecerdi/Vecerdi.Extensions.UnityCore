## Version 1.0.0

### New Rules

| Rule ID | Category | Severity | Notes                                                       |
|---------|----------|----------|-------------------------------------------------------------|
| VUC0001 | Usage    | Error    | Class must be partial to use [Subscribable]                 |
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

## Version 3.1.0

### New Suppressions

| Rule ID | Suppressed ID | Justification                                                                        |
|---------|---------------|--------------------------------------------------------------------------------------|
| VUC0006 | CA1510        | A UnityEngine.Object checked with == also catches a destroyed object                 |
| VUC0007 | IDE0032       | A serialized field can't become an auto-property without losing its serialized data |
| VUC0008 | UNT0029       | OrNull() turns a destroyed Unity object into a real null                            |
| VUC0009 | UNT0007       | OrNull() turns a destroyed Unity object into a real null                            |
| VUC0010 | UNT0008       | OrNull() turns a destroyed Unity object into a real null                            |
| VUC0011 | UNT0023       | OrNull() turns a destroyed Unity object into a real null                            |
| VUC0012 | CA1822        | Odin's [ShowInInspector] sorts static members after instance ones                   |
| VUC0013 | IDE0044       | Odin's [ShowInInspector] edits the field                                            |
| VUC0014 | CA1823        | Odin's [ShowInInspector] uses the field                                             |

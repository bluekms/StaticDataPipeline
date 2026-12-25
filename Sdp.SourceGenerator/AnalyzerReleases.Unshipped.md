; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|------
SDP0001 | Sdp.SourceGenerator | Error | StaticDataRecord must be partial
SDP0002 | Sdp.SourceGenerator | Error | Containing type must be partial
SDP0003 | Sdp.SourceGenerator | Error | Only one [Key] attribute is allowed per record
SDP0004 | Sdp.SourceGenerator | Error | CSV mapper does not support this parameter
SDP0006 | Sdp.SourceGenerator | Error | Type must declare a primary constructor
SDP0008 | Sdp.SourceGenerator | Error | Collection parameter cannot be nullable
SDP0009 | Sdp.SourceGenerator | Error | SingleColumnCollection cannot be used on FrozenDictionary
SDP0010 | Sdp.SourceGenerator | Error | Range bound cannot be read as the parameter type or is out of its range
SDP0011 | Sdp.SourceGenerator | Error | Use the numeric [Range] form instead of the string form
SDP0012 | Sdp.SourceGenerator | Error | Generation target cannot be generic
SDP0014 | Sdp.SourceGenerator | Error | Length maximum must be at least 1
SDP0015 | Sdp.SourceGenerator | Error | Range minimum must not exceed maximum
SDP0016 | Sdp.SourceGenerator | Error | Attribute is not applicable to this parameter type
SDP0017 | Sdp.SourceGenerator | Error | FrozenDictionary value record must have exactly one [Key] parameter
SDP0018 | Sdp.SourceGenerator | Error | FrozenDictionary key type must match the value record's [Key] parameter
SDP0019 | Sdp.SourceGenerator | Error | Length minimum must be non-negative
SDP0020 | Sdp.SourceGenerator | Error | Attribute argument must not be null
SDP0021 | Sdp.SourceGenerator | Error | Strongly typed wrapper cannot wrap a nullable value
SDP0022 | Sdp.SourceGenerator | Error | [Key] parameter cannot be nullable
SDP0023 | Sdp.SourceGenerator | Error | Compared column must be a parameter of the same record
SDP0024 | Sdp.SourceGenerator | Error | Compared columns must have the same type
SDP0025 | Sdp.SourceGenerator | Error | Compared column must not be a collection or an ignored parameter
SDP0026 | Sdp.SourceGenerator | Error | Column cannot be compared with itself
SDP0027 | Sdp.SourceGenerator | Warning | Same comparison is declared on both columns
SDP0028 | Sdp.SourceGenerator | Error | Interval column must be a parameter of the record
SDP0029 | Sdp.SourceGenerator | Error | Interval start and end must be ordered columns of the same type
SDP0030 | Sdp.SourceGenerator | Error | Interval GroupBy must be a single-value column and cannot be nullable
SDP0031 | Sdp.SourceGenerator | Error | EndInclusive with AllowGap = false requires an integer column
SDP0032 | Sdp.SourceGenerator | Error | Interval start and end must be different columns
SDP0033 | Sdp.SourceGenerator | Error | Record used as a parameter type must have a parameter without [Ignore]
SDP0034 | Sdp.SourceGenerator | Error | Length range bounds must differ
SDP0035 | Sdp.SourceGenerator | Error | StaticDataRecord must be sealed
SDP0036 | Sdp.SourceGenerator | Warning | [Key] and [Ignore] are used on the same parameter
SDP0037 | Sdp.SourceGenerator | Error | Member of an enum used as [Key] must have an explicit value
SDP0202 | Sdp.SourceGenerator | Error | TableSet record must be partial
SDP0203 | Sdp.SourceGenerator | Error | Type derived from StaticDataTable must be partial
SDP0204 | Sdp.SourceGenerator | Error | [ForeignKey] and [SwitchForeignKey] cannot coexist
SDP0205 | Sdp.SourceGenerator | Error | Foreign key target TableSet parameter not found
SDP0206 | Sdp.SourceGenerator | Error | Foreign key target column not found
SDP0207 | Sdp.SourceGenerator | Error | Foreign key target is SingleColumnCollection
SDP0208 | Sdp.SourceGenerator | Error | SwitchForeignKey duplicate condition value
SDP0209 | Sdp.SourceGenerator | Error | SwitchForeignKey condition column not found
SDP0210 | Sdp.SourceGenerator | Error | SwitchForeignKey condition columns must be identical
SDP0211 | Sdp.SourceGenerator | Error | Foreign key column type does not match target column type
SDP0212 | Sdp.SourceGenerator | Error | SwitchForeignKey condition value never matches the enum condition column at load
SDP0213 | Sdp.SourceGenerator | Error | TableSet parameter must be a type derived from StaticDataTable
SDP0214 | Sdp.SourceGenerator | Error | Foreign key target column is a collection type
SDP0215 | Sdp.SourceGenerator | Error | Table record type must have [StaticDataRecord]
SDP0216 | Sdp.SourceGenerator | Error | TableSet must be a record declared in this project
SDP0217 | Sdp.SourceGenerator | Error | TableSet parameter table must be declared in this project
SDP0218 | Sdp.SourceGenerator | Error | StaticDataManager type arguments must be closed types
SDP0219 | Sdp.SourceGenerator | Error | Type derived from StaticDataManager must be partial
SDP0220 | Sdp.SourceGenerator | Error | SwitchForeignKey condition value never matches the integral condition column at load
SDP0221 | Sdp.SourceGenerator | Error | SwitchForeignKey condition value never matches the bool condition column at load
SDP0222 | Sdp.SourceGenerator | Error | SwitchForeignKey condition value never matches the char condition column at load
SDP0223 | Sdp.SourceGenerator | Error | SwitchForeignKey condition value never matches the Guid condition column at load
SDP0224 | Sdp.SourceGenerator | Error | SwitchForeignKey condition column must not be a collection
SDP0225 | Sdp.SourceGenerator | Error | SwitchForeignKey equivalent condition value
SDP0227 | Sdp.SourceGenerator | Error | SwitchForeignKey condition column must be a single-value type
SDP0228 | Sdp.SourceGenerator | Error | SwitchForeignKey condition value cannot be parsed as the condition column type
SDP0229 | Sdp.SourceGenerator | Error | ForeignKey cannot be used inside a strongly typed wrapper
SDP0230 | Sdp.SourceGenerator | Error | ForeignKey cannot be used on an ignored parameter
SDP0231 | Sdp.SourceGenerator | Error | TableSet parameter cannot be nullable
SDP0232 | Sdp.SourceGenerator | Error | Table must derive directly from StaticDataTable
SDP0233 | Sdp.SourceGenerator | Error | Member of an enum targeted by a numeric or string foreign key must have an explicit value
SDP0301 | Sdp.SourceGenerator | Error | ViewSet record must be partial
SDP0302 | Sdp.SourceGenerator | Error | ViewSet parameter cannot be nullable
SDP0303 | Sdp.SourceGenerator | Error | Type derived from StaticDataView must be partial
SDP0304 | Sdp.SourceGenerator | Error | Type derived from StaticDataView must have a single constructor accepting TTableSet
SDP0305 | Sdp.SourceGenerator | Error | ViewSet parameter must be a type derived from StaticDataView
SDP0306 | Sdp.SourceGenerator | Error | ViewSet must be a record declared in this project
SDP0307 | Sdp.SourceGenerator | Error | ViewSet cannot be shared by StaticDataManagers with different TableSets
SDP0308 | Sdp.SourceGenerator | Error | View must target the StaticDataManager's TableSet
SDP0309 | Sdp.SourceGenerator | Error | ViewSet parameter view must be declared in this project

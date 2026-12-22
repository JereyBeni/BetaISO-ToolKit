# Compatibility

## Host application

The current desktop application targets .NET 10 and WPF on Windows. Development is aimed at Windows 10 and Windows 11 hosts.

## Media inspection status

| Media family / format | Current status |
|---|---|
| Modern Windows ISO containing WIM | Partial scanner support |
| Modern Windows ISO containing ESD | Metadata reader path; broader validation needed |
| Split install SWM set | Supported when complete; more test coverage needed |
| Extracted modern setup folder | Partial scanner support |
| boot.wim metadata fallback | Partial support |
| Windows 1.x–3.x floppy media | Not implemented |
| Windows 95/98/ME media | Not implemented |
| Windows NT 3.x/4.x media | Not implemented |
| Windows 2000/XP/Server 2003 text-mode setup | Not implemented |
| Older Longhorn/Vista setup variations | Requires generation-specific validation |
| Non-Windows media | Out of scope |

Partial means a code path exists, not that every historical layout is guaranteed to work.

## Modification support

Lite Builder, Big Builder, Program Integrator, ISO reconstruction and boot validation are not implemented. No Windows generation is supported for modification until its adapter and end-to-end tests exist.

## Release policy

A generation is supported only after representative legal test media has been scanned, expected metadata is detected, malformed media fails safely, classification tests pass, and modification workflows preserve required setup and boot behavior.

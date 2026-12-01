# Task Manager Alternative

A Windows Task Manager alternative designed for standard-user operation. It explicitly requests asInvoker and will never request administrator privileges or UAC elevation.

Initial milestone: live process inventory, process search, per-process CPU time and memory, and end-task with confirmation. Planned modules include CPU/memory/disk/GPU performance, startup apps, services, users, details, network activity, and app history. Windows may restrict protected process operations; this app reports those restrictions rather than elevating.

Portable Windows x64 ZIP builds are produced by GitHub Actions.
# Fallout Terminal

How to install on **Raspberry Pi**?

First install .NET if not already installed:
```bash
curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0
```

Then download and run repo:
```bash
git clone https://github.com/nullsoftware/FalloutTerminal.git
cd FalloutTerminal/FalloutTerminal
dotnet run
```
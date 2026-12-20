# CETYS_LabInventory

## Getting started with Just

This repository includes a root-level `justfile` that wraps the .NET solution commands. Install the [Just command runner](https://just.systems/) and the .NET SDK required by the projects (currently .NET 11), then run these commands from the repository root:

```text
just                 # List available recipes
just restore         # Restore solution dependencies
just build           # Build the complete solution
just test            # Run solution tests
just run-api         # Start the API at http://localhost:5037
just run-worker      # Start the background worker
just clean           # Clean solution build outputs
```

Run `just run-api` and `just run-worker` in separate terminals to run both processes locally. The API's HTTP launch profile is selected explicitly. The worker runs until stopped with Ctrl+C.

The solution file is in `CETYS_LabInventory/`; the root `justfile` sets that as the working directory so recipes can refer to projects and the solution with paths relative to that directory. The API and worker are separate processes, and these recipes do not provision external services such as PostgreSQL. Configure any required connection strings through local .NET user-secrets or environment variables rather than committing credentials.

## Reverse-proxy deployment

A Docker Compose deployment with Caddy serving the frontend, routing `/api/*` to the API, and issuing HTTPS certificates from a persistent private CA is documented in [the Caddy deployment guide](docs/deployment/caddy.md). The guide covers startup, client CA trust, hostname and port customization, and extending the proxy configuration.

## Maintaining the justfile

Keep the root `justfile` as the entry point for routine development commands. Add focused recipes as new workflows appear (for example, database setup, formatting, or container orchestration), and compose common prerequisites using Just recipe dependencies rather than repeating commands. Keep paths relative to `CETYS_LabInventory/`, preserve the whole-solution build and test commands, and update this section whenever recipe names, prerequisites, or startup behavior change. Run `just --list` after editing to confirm that Just recognizes the recipes.


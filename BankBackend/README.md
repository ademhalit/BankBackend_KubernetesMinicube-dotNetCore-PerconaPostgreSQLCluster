# BankBackend Source

This folder contains the ASP.NET Core backend source code for the banking
application.

The Kubernetes manifests use a published Docker image for quick deployment. The
source code is included so developers can inspect the application, add features,
and build their own backend image when needed.

Project-level documentation is in:

```text
../README.md
```

That README covers the Kubernetes architecture, PostgreSQL operator choices,
database initialization, demo seed data, and migration between Percona and
CrunchyData PostgreSQL clusters.

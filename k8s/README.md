# Kubernetes Manifests

This directory contains the Kubernetes manifests for the BankBackend demo.

For a normal deployment, choose one database operator path:

```text
k8s/percona/
k8s/crunchydata/
```

Shared manifests:

```text
k8s/namespace.yaml       # creates bank-app namespace
k8s/demo-data/           # optional demo users, accounts, and test credentials
k8s/migrate/             # schema-level migration Jobs between operators
```

Both operator paths use the same backend image and the same application schema:

```text
bankapp
```

`databaseInitSQL` creates the empty application schema on first database
initialization. Demo data is intentionally loaded separately.

Do not recursively apply a whole operator directory unless you intentionally
want to include its `jobs/` subdirectory. For a fresh install, apply the cluster
manifest and backend manifest explicitly.

Typical order:

```bash
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/<operator>/...-postgres-cluster.yaml
kubectl apply -f k8s/<operator>/bankbackend.yaml
```

See the root `README.md` for full operator installation and migration steps.

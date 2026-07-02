# Percona Operator Path

This directory runs the project with Percona Operator for PostgreSQL.

It contains:

```text
percona-postgres-cluster.yaml   # ConfigMap + PerconaPGCluster
bankbackend.yaml                # backend Deployment + Service
jobs/db-init-job.yaml           # optional idempotent schema init Job
```

Fresh install:

```bash
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/percona/percona-postgres-cluster.yaml
kubectl -n bank-app get perconapgcluster,pods,svc
kubectl apply -f k8s/percona/bankbackend.yaml
```

Optional demo users and accounts:

```bash
kubectl apply -f k8s/demo-data/seed-configmap.yaml
kubectl apply -f k8s/demo-data/seed-demo-percona.yaml
kubectl -n bank-app logs job/seed-demo-data -f
```

Plaintext test credentials for the seeded users are documented in
`k8s/demo-data/README.md`.

Optional safety-net init Job:

```bash
kubectl apply -f k8s/percona/jobs/db-init-job.yaml
kubectl -n bank-app logs job/db-init-job -f
```

The backend expects this generated Secret:

```text
bank-db-percona-pguser-bankapp
```

Useful checks:

```bash
kubectl -n bank-app get perconapgcluster bank-db-percona
kubectl -n bank-app get secret bank-db-percona-pguser-bankapp -o yaml
kubectl -n bank-app logs deploy/bankbackend
```

To migrate from CrunchyData to Percona, use:

```bash
kubectl apply -f k8s/migrate/crunchy-to-percona-job.yaml
```

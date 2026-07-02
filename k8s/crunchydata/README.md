# CrunchyData Operator Path

This directory runs the project with CrunchyData Postgres Operator.

It contains:

```text
crunchy-postgres-cluster.yaml   # ConfigMap + PostgresCluster
bankbackend.yaml                # backend Deployment + Service
jobs/db-init-job.yaml           # optional idempotent schema init Job
```

Fresh install:

```bash
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/crunchydata/crunchy-postgres-cluster.yaml
kubectl -n bank-app get postgrescluster,pods,svc
kubectl apply -f k8s/crunchydata/bankbackend.yaml
```

Optional demo users and accounts:

```bash
kubectl apply -f k8s/demo-data/seed-configmap.yaml
kubectl apply -f k8s/demo-data/seed-demo-crunchy.yaml
kubectl -n bank-app logs job/seed-demo-data -f
```

Plaintext test credentials for the seeded users are documented in
`k8s/demo-data/README.md`.

Optional safety-net init Job:

```bash
kubectl apply -f k8s/crunchydata/jobs/db-init-job.yaml
kubectl -n bank-app logs job/db-init-job -f
```

The backend expects this generated Secret:

```text
bank-db-crunchy-pguser-bankapp
```

Useful checks:

```bash
kubectl -n bank-app get postgrescluster bank-db-crunchy
kubectl -n bank-app get secret bank-db-crunchy-pguser-bankapp -o yaml
kubectl -n bank-app logs deploy/bankbackend
```

To migrate from Percona to CrunchyData, use:

```bash
kubectl apply -f k8s/migrate/percona-to-crunchy-job.yaml
```

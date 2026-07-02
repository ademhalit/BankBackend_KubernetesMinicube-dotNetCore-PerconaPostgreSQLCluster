# BankBackend on Kubernetes with PostgreSQL Operators

BankBackend is an ASP.NET Core banking application deployed on Kubernetes with
operator-managed PostgreSQL. The same backend image can run against either:

- Percona Operator for PostgreSQL
- CrunchyData Postgres Operator

For a normal install, choose one operator path. For a migration test, both
PostgreSQL clusters can temporarily run side by side in the same `bank-app`
namespace, and the application data can be moved between them without changing
the backend image.

Turkish documentation is available in `README.tr.md`.

## Features

Customers can log in, open multiple bank accounts, view balances, inspect
transaction history, and transfer money between their own accounts or to another
customer account. Transfers are handled atomically by the backend.

The database also contains business logic. Transfers greater than 50,000 are
recorded in `bankapp.risk_masasi` by a PostgreSQL trigger and trigger function.
Administrators can view all accounts, total money in the system, and suspicious
transaction records.

## Architecture

```text
Browser
  |
  v
bankbackend Service (NodePort)
  |
  v
bankbackend Deployment
  |
  v
Operator-generated pguser Secret
  |
  v
PgBouncer Service
  |
  v
PostgreSQL primary and replica pods
  |
  v
PVC-backed PostgreSQL storage
```

The backend reads database connection values from the operator-generated Secret.
The manifests do not require a connection string to be hardcoded in Kubernetes
YAML or source code.

## Database

The app uses a dedicated PostgreSQL schema:

```text
bankapp
```

Main database objects:

- `bankapp.musteriler`
- `bankapp.hesaplar`
- `bankapp.islem_hareketleri`
- `bankapp.risk_masasi`
- `bankapp.sp_GenelIstatistik()`
- `bankapp.fn_SupheliIslemKontrol()`
- `trg_SupheliIslem`

`databaseInitSQL` creates the schema, tables, functions, trigger, and grants on
first cluster initialization. Demo users are loaded separately from
`k8s/demo-data/`.

## Repository Layout

```text
BankBackend/
  Dockerfile
  Controllers/
  Data/
  Models/
  wwwroot/

k8s/
  namespace.yaml
  percona/
    percona-postgres-cluster.yaml
    bankbackend.yaml
    jobs/db-init-job.yaml
  crunchydata/
    crunchy-postgres-cluster.yaml
    bankbackend.yaml
    jobs/db-init-job.yaml
  demo-data/
    seed-configmap.yaml
    seed-demo-percona.yaml
    seed-demo-crunchy.yaml
  migrate/
    percona-to-crunchy-job.yaml
    crunchy-to-percona-job.yaml
```

The backend source code is included so developers can inspect the app, add
features, and build their own image if they fork the project.

## Operator Choice

Both operator paths provide the same project behavior:

- PostgreSQL HA with one primary and replicas
- PgBouncer connection endpoint
- pgBackRest repository storage
- first-boot `databaseInitSQL`
- generated database user Secret
- Kubernetes Deployment and Service for the backend
- optional demo seed Job
- migration Job examples

Choose Percona when you want Percona images and the `PerconaPGCluster` custom
resource. Choose CrunchyData when you want the native CrunchyData
`PostgresCluster` custom resource.

This project does not claim one operator is faster or more reliable. That needs
workload-specific testing.

## Prerequisites

- Docker Desktop or another working Kubernetes container runtime
- Minikube or a Kubernetes cluster
- `kubectl`
- At least one PostgreSQL operator installed

For local migration tests, a larger Minikube profile is recommended:

```bash
minikube start --cpus=4 --memory=8192
```

## Install Operators

Create the application namespace:

```bash
kubectl apply -f k8s/namespace.yaml
```

Install Percona Operator 3.x:

```bash
kubectl create namespace pg-operator
kubectl apply --server-side -n pg-operator \
  -f https://raw.githubusercontent.com/percona/percona-postgresql-operator/v3.0.0/deploy/cw-bundle.yaml
```

Install CrunchyData Postgres Operator:

```bash
git clone https://github.com/CrunchyData/postgres-operator
cd postgres-operator
kubectl apply -k config/namespace
kubectl apply --server-side -k config/default
```

For a simple install, only one operator is needed. For migration testing, both
operators must be installed because source and target clusters run at the same
time.

## Fresh Install: Percona

```bash
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/percona/percona-postgres-cluster.yaml
kubectl -n bank-app get perconapgcluster,pods,svc
kubectl apply -f k8s/percona/bankbackend.yaml
```

Optional demo data:

```bash
kubectl apply -f k8s/demo-data/seed-configmap.yaml
kubectl apply -f k8s/demo-data/seed-demo-percona.yaml
kubectl -n bank-app logs job/seed-demo-data -f
```

Seed login credentials are listed in `k8s/demo-data/README.md`.

## Fresh Install: CrunchyData

```bash
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/crunchydata/crunchy-postgres-cluster.yaml
kubectl -n bank-app get postgrescluster,pods,svc
kubectl apply -f k8s/crunchydata/bankbackend.yaml
```

Optional demo data:

```bash
kubectl apply -f k8s/demo-data/seed-configmap.yaml
kubectl apply -f k8s/demo-data/seed-demo-crunchy.yaml
kubectl -n bank-app logs job/seed-demo-data -f
```

Seed login credentials are listed in `k8s/demo-data/README.md`.

## Demo Seed Credentials

The seed SQL stores password hashes, but these are the plaintext passwords to
use in the application:

```text
99999999999 / 1111  Admin
88888888888 / 2222  Admin2
11111111111 / 1234  Ahmet Yilmaz
22222222222 / 1234  Ayse Demir
33333333333 / 1234  Fatma Kaya
44444444444 / 1234  Mehmet Celik
55555555555 / 1234  Zeynep Arslan
```

## Open the App

```bash
kubectl -n bank-app port-forward svc/bankbackend 18080:80
```

Open:

```text
http://127.0.0.1:18080
```

## Safety-Net Init Job

The normal schema creation path is `databaseInitSQL`. If a cluster already
exists and the base schema needs to be applied again, run the operator-specific
init Job:

```bash
kubectl apply -f k8s/percona/jobs/db-init-job.yaml
kubectl -n bank-app logs job/db-init-job -f
```

or:

```bash
kubectl apply -f k8s/crunchydata/jobs/db-init-job.yaml
kubectl -n bank-app logs job/db-init-job -f
```

The init Job is idempotent and does not insert demo data.

## Migration

Migration Jobs copy only the `bankapp` schema. They intentionally do not copy
operator-owned schemas such as PgBouncer or audit internals.

Before migration:

- install both operators
- start the target PostgreSQL cluster
- stop backend writes with `replicas=0`
- verify both generated pguser Secrets contain a `uri` key

Percona to CrunchyData:

```bash
kubectl apply -f k8s/crunchydata/crunchy-postgres-cluster.yaml
kubectl -n bank-app get pods -w

kubectl -n bank-app scale deployment bankbackend --replicas=0
kubectl apply -f k8s/migrate/percona-to-crunchy-job.yaml
kubectl -n bank-app wait --for=condition=complete job/db-migrate-p2c --timeout=600s
kubectl apply -f k8s/crunchydata/bankbackend.yaml
```

CrunchyData to Percona:

```bash
kubectl apply -f k8s/percona/percona-postgres-cluster.yaml
kubectl -n bank-app get pods -w

kubectl -n bank-app scale deployment bankbackend --replicas=0
kubectl apply -f k8s/migrate/crunchy-to-percona-job.yaml
kubectl -n bank-app wait --for=condition=complete job/db-migrate-c2p --timeout=600s
kubectl apply -f k8s/percona/bankbackend.yaml
```

After migration, verify:

```bash
kubectl -n bank-app get deploy,pods,svc
kubectl -n bank-app logs deploy/bankbackend
```

## Verification

```bash
kubectl -n bank-app get all
kubectl -n bank-app get secrets
kubectl -n bank-app port-forward svc/bankbackend 18080:80
curl http://127.0.0.1:18080/api/Musterilers/Istatistik
```

There should be only one `bankbackend` Deployment at a time. Switching operator
paths updates that same Deployment to read a different generated Secret.

## License

This project is licensed under the MIT License. See `LICENSE`.

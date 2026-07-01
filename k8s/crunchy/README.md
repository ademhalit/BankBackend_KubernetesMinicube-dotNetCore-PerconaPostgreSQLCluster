# CrunchyData PostgreSQL Operator Path

This directory contains an alternative Kubernetes path for running the project
with CrunchyData Postgres Operator instead of Percona PostgreSQL Operator.

Use only one PostgreSQL operator path for this project at a time:

- `k8s/percona-postgres-cluster.yaml`
- `k8s/crunchy/crunchy-postgres-cluster.yaml`

Percona Operator for PostgreSQL is based on the Crunchy PostgreSQL operator
stack and can create Crunchy `PostgresCluster` resources internally. Installing
both operators in the same small Minikube cluster can cause CRD/controller
confusion, so this directory is intended as an alternative deployment path.

## Install CrunchyData Operator

Follow the official CrunchyData PGO installation flow:

```bash
git clone https://github.com/CrunchyData/postgres-operator.git
cd postgres-operator
git checkout v6.0.2
kubectl apply -k config/namespace
kubectl apply --server-side -k config/default
```

Check the operator:

```bash
kubectl get pods -n postgres-operator
```

## Deploy Crunchy PostgreSQL

```bash
kubectl apply -f k8s/crunchy/crunchy-postgres-cluster.yaml
```

This manifest creates:

- `postgres-operator` Namespace
- `bank-db-bootstrap-sql` ConfigMap
- `bank-postgres-crunchy` PostgresCluster
- `bank-db-init-crunchy` Job

The Job waits for the Crunchy-generated user Secret and PgBouncer endpoint,
then runs the SQL from the ConfigMap against `bankdb`.

## Deploy the Backend

```bash
kubectl apply -f k8s/crunchy/bankbackend.yaml
```

The backend reads database connection values from:

```text
bank-postgres-crunchy-pguser-bankapp
```

Crunchy includes PgBouncer connection keys in that Secret when PgBouncer is
enabled.

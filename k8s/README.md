# Kubernetes Manifests

This directory contains the Kubernetes manifests for running the BankBackend app
with Percona PostgreSQL Operator on Kubernetes or Minikube.

Every Job that needs SQL includes its own ConfigMap in the same YAML file.

## Image

The backend Deployment uses this image:

```text
docker.io/ademhalit/bankbackend-csharp-dotnet-kubernetes:bankapp-schema-no-secret
```


## First Install

Apply the Percona PostgreSQL manifest first:

```bash
kubectl apply -f k8s/percona-postgres-cluster.yaml
```

This manifest contains both:

- `bank-db-bootstrap-sql` ConfigMap
- `bank-postgres` PerconaPGCluster

The Percona Operator reads:

```yaml
databaseInitSQL:
  name: bank-db-bootstrap-sql
  key: init.sql
```

When the PostgreSQL cluster is initialized for the first time, the operator runs
the SQL from that ConfigMap.

The first boot SQL creates:

- `bankapp` schema
- `bankapp.musteriler`
- `bankapp.hesaplar`
- `bankapp.islem_hareketleri`
- `bankapp.risk_masasi`
- `bankapp.sp_GenelIstatistik()`
- `bankapp.fn_SupheliIslemKontrol()`
- `trg_SupheliIslem` trigger
- Initial admin and customer seed data

Wait until the cluster is ready:

```bash
kubectl get perconapgcluster -n postgres-operator
kubectl get pods -n postgres-operator
```

Then deploy the backend:

```bash
kubectl apply -f k8s/bankbackend.yaml
```

Open it locally with Minikube:

```bash
minikube service bankbackend -n postgres-operator --url
```

## Safety-Net Init Job

`db-init-job.yaml` is a declarative safety-net bootstrap job.

It contains both:

- `bank-db-init-scripts` ConfigMap
- `bank-db-init` Job

Use it only when:

- You already have a PostgreSQL cluster and want to apply the base schema/seed.
- You want a backup path if first-boot `databaseInitSQL` did not run as expected.

Run it with:

```bash
kubectl apply -f k8s/db-init-job.yaml
kubectl logs -n postgres-operator job/bank-db-init -f
```

If the Job already exists and you want to run it again:

```bash
kubectl delete job bank-db-init -n postgres-operator --ignore-not-found
kubectl apply -f k8s/db-init-job.yaml
kubectl logs -n postgres-operator job/bank-db-init -f
```

This Job is idempotent. It uses `CREATE TABLE IF NOT EXISTS`,
`CREATE OR REPLACE FUNCTION`, `DROP TRIGGER IF EXISTS`, and `ON CONFLICT`.

It is not a reset job. It will not delete customers, accounts, transfers, or
risk records that were added later.

## Optional Seed 2 Job

`db-seed-2-job.yaml` is an example seed Job that can be customized by someone
who clones the repository.

It contains both:

- `bank-db-seed-2-scripts` ConfigMap
- `bank-db-seed-2` Job

It adds one extra admin and three extra customers. Apply it only when you want
that extra example seed-test data:

```bash
kubectl apply -f k8s/db-seed-2-job.yaml
kubectl logs -n postgres-operator job/bank-db-seed-2 -f
```

If you edit the YAML and want to run it again:

```bash
kubectl delete job bank-db-seed-2 -n postgres-operator --ignore-not-found
kubectl apply -f k8s/db-seed-2-job.yaml
kubectl logs -n postgres-operator job/bank-db-seed-2 -f
```

## Manual Migrations

For real schema changes after the first install, create a new migration SQL file
and run it with a dedicated Job.

Example SQL:

```sql
ALTER TABLE bankapp.musteriler
ADD COLUMN IF NOT EXISTS email VARCHAR(120);
```

Example Job pattern:

```yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: bank-db-migration-001
  namespace: postgres-operator
data:
  migration.sql: |
    ALTER TABLE bankapp.musteriler
    ADD COLUMN IF NOT EXISTS email VARCHAR(120);
---
apiVersion: batch/v1
kind: Job
metadata:
  name: bank-db-migration-001
  namespace: postgres-operator
spec:
  template:
    spec:
      restartPolicy: Never
      containers:
        - name: migration
          image: docker.io/library/postgres:18
          env:
            - name: PGHOST
              valueFrom:
                secretKeyRef:
                  name: bankapp-pguser
                  key: pgbouncer-host
            - name: PGPORT
              valueFrom:
                secretKeyRef:
                  name: bankapp-pguser
                  key: pgbouncer-port
            - name: PGDATABASE
              valueFrom:
                secretKeyRef:
                  name: bankapp-pguser
                  key: dbname
            - name: PGUSER
              valueFrom:
                secretKeyRef:
                  name: bankapp-pguser
                  key: user
            - name: PGPASSWORD
              valueFrom:
                secretKeyRef:
                  name: bankapp-pguser
                  key: password
          command:
            - /bin/sh
            - -ec
            - psql -v ON_ERROR_STOP=1 -f /sql/migration.sql
          volumeMounts:
            - name: sql
              mountPath: /sql
              readOnly: true
      volumes:
        - name: sql
          configMap:
            name: bank-db-migration-001
```

This pattern keeps migrations declarative: the SQL and the Job that runs it live
in the same YAML file.
Job takes the configmap as a file . 



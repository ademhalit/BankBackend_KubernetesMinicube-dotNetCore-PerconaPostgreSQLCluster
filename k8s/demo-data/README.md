# Demo Data

This directory contains optional demo data for local testing.

Apply the shared SQL ConfigMap first:

```bash
kubectl apply -f k8s/demo-data/seed-configmap.yaml
```

Then choose the Job for the active PostgreSQL operator:

```bash
kubectl apply -f k8s/demo-data/seed-demo-percona.yaml
```

or:

```bash
kubectl apply -f k8s/demo-data/seed-demo-crunchy.yaml
```

Follow the Job logs:

```bash
kubectl -n bank-app logs job/seed-demo-data -f
```

## Test Logins

The SQL stores password hashes because the application compares hashed
passwords. Use these plaintext passwords in the login page:

```text
99999999999 / 1111  Admin
88888888888 / 2222  Admin2
11111111111 / 1234  Ahmet Yilmaz
22222222222 / 1234  Ayse Demir
33333333333 / 1234  Fatma Kaya
44444444444 / 1234  Mehmet Celik
55555555555 / 1234  Zeynep Arslan
```

## Seeded Accounts

```text
TRBANK-ADMIN-001   Admin      0.00
TRBANK-ADMIN2-001  Admin2     0.00
TRBANK-AHMET-001   Ahmet  100000.00
TRBANK-AYSE-001    Ayse    25000.00
TRBANK-FATMA-001   Fatma   50000.00
TRBANK-MEHMET-001  Mehmet  75000.00
TRBANK-ZEYNEP-001  Zeynep  30000.00
```

The transfer form expects the receiver account ID, not the account number.
Account IDs can be seen in the application account cards or by querying the
database.

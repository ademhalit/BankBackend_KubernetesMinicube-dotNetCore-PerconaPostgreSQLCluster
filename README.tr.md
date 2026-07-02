# Kubernetes ve PostgreSQL Operator ile BankBackend

Bu proje ASP.NET Core ile yazılmış BankBackend uygulamasını Kubernetes üzerinde
çalıştırır. PostgreSQL tarafı bir operator tarafından yönetilir.

Aynı backend image'ı iki farklı PostgreSQL operator yolu ile çalışabilir:

- Percona Operator for PostgreSQL
- CrunchyData Postgres Operator

Normal kurulumda bunlardan biri seçilir. Migration testinde iki PostgreSQL
cluster aynı `bank-app` namespace'i içinde geçici olarak yan yana çalışabilir ve
uygulama verisi iki yönlü taşınabilir.

## Uygulama Özellikleri

Müşteriler giriş yapabilir, birden fazla hesap açabilir, bakiyelerini ve işlem
geçmişlerini görebilir. Kendi hesapları arasında veya başka müşterilerin
hesaplarına para transferi yapabilirler. Transfer backend tarafında atomik
çalışır.

50.000 üzeri transferlerde PostgreSQL trigger'ı çalışır ve işlem
`bankapp.risk_masasi` tablosuna şüpheli işlem olarak kaydedilir. Yöneticiler
tüm hesapları, toplam parayı ve şüpheli işlem kayıtlarını görebilir.

## Mimari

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
Operator tarafından üretilen pguser Secret
  |
  v
PgBouncer Service
  |
  v
PostgreSQL primary ve replica pod'ları
  |
  v
PVC üzerindeki PostgreSQL diskleri
```

Backend veritabanı bağlantı bilgilerini operator'ın ürettiği Secret içinden
okur. Kubernetes manifestlerinde açık connection string tutulmaz.

## Veritabanı

Uygulama özel bir schema kullanır:

```text
bankapp
```

Ana objeler:

- `bankapp.musteriler`
- `bankapp.hesaplar`
- `bankapp.islem_hareketleri`
- `bankapp.risk_masasi`
- `bankapp.sp_GenelIstatistik()`
- `bankapp.fn_SupheliIslemKontrol()`
- `trg_SupheliIslem`

İlk açılış SQL'i schema, tablo, function, trigger ve grant oluşturur. Demo
kullanıcılar ayrı olarak `k8s/demo-data/` ile yüklenir.

## Klasör Yapısı

```text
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

Backend kaynak kodu repoda bulunur; projeyi fork eden kişiler uygulamayı
inceleyebilir, özellik ekleyebilir ve kendi image'larını üretebilir.

## Operator Seçimi

İki yol da aynı proje davranışını sağlar:

- PostgreSQL HA
- PgBouncer bağlantı endpoint'i
- pgBackRest repository storage
- ilk açılışta `databaseInitSQL`
- generated database user Secret
- backend Deployment ve Service
- opsiyonel demo seed Job
- migration Job örnekleri

Percona yolunda `PerconaPGCluster` kullanılır. CrunchyData yolunda native
`PostgresCluster` kullanılır. Bu repo iki operator'den birinin daha hızlı veya
daha güvenilir olduğunu iddia etmez; bunun için workload testi gerekir.

## Gereksinimler

- Docker Desktop veya çalışan bir Kubernetes container runtime
- Minikube veya Kubernetes cluster
- `kubectl`
- En az bir PostgreSQL operator

Migration testi için önerilen Minikube:

```bash
minikube start --cpus=4 --memory=8192
```

## Operator Kurulumu

Uygulama namespace'i:

```bash
kubectl apply -f k8s/namespace.yaml
```

Percona Operator 3.x:

```bash
kubectl create namespace pg-operator
kubectl apply --server-side -n pg-operator \
  -f https://raw.githubusercontent.com/percona/percona-postgresql-operator/v3.0.0/deploy/cw-bundle.yaml
```

CrunchyData Postgres Operator:

```bash
git clone https://github.com/CrunchyData/postgres-operator
cd postgres-operator
kubectl apply -k config/namespace
kubectl apply --server-side -k config/default
```

Normal kurulumda tek operator yeterlidir. Migration testinde iki operator de
kurulu olmalıdır.

## Temiz Kurulum: Percona

```bash
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/percona/percona-postgres-cluster.yaml
kubectl -n bank-app get perconapgcluster,pods,svc
kubectl apply -f k8s/percona/bankbackend.yaml
```

Opsiyonel demo veri:

```bash
kubectl apply -f k8s/demo-data/seed-configmap.yaml
kubectl apply -f k8s/demo-data/seed-demo-percona.yaml
kubectl -n bank-app logs job/seed-demo-data -f
```

Seed ile gelen giriş bilgileri `k8s/demo-data/README.md` içinde listelenir.

## Temiz Kurulum: CrunchyData

```bash
kubectl apply -f k8s/namespace.yaml
kubectl apply -f k8s/crunchydata/crunchy-postgres-cluster.yaml
kubectl -n bank-app get postgrescluster,pods,svc
kubectl apply -f k8s/crunchydata/bankbackend.yaml
```

Opsiyonel demo veri:

```bash
kubectl apply -f k8s/demo-data/seed-configmap.yaml
kubectl apply -f k8s/demo-data/seed-demo-crunchy.yaml
kubectl -n bank-app logs job/seed-demo-data -f
```

Seed ile gelen giriş bilgileri `k8s/demo-data/README.md` içinde listelenir.

## Demo Seed Giriş Bilgileri

Seed SQL içinde parolalar hash olarak durur. Uygulamada giriş yapmak için düz
parolalar şunlardır:

```text
99999999999 / 1111  Admin
88888888888 / 2222  Admin2
11111111111 / 1234  Ahmet Yilmaz
22222222222 / 1234  Ayse Demir
33333333333 / 1234  Fatma Kaya
44444444444 / 1234  Mehmet Celik
55555555555 / 1234  Zeynep Arslan
```

## Uygulamayı Açma

```bash
kubectl -n bank-app port-forward svc/bankbackend 18080:80
```

Sonra:

```text
http://127.0.0.1:18080
```

## Safety-Net Init Job

Normal schema kurulum yolu `databaseInitSQL` alanıdır. Var olan bir cluster'a
base schema'yı tekrar uygulamak gerekirse ilgili init Job kullanılabilir:

```bash
kubectl apply -f k8s/percona/jobs/db-init-job.yaml
kubectl -n bank-app logs job/db-init-job -f
```

veya:

```bash
kubectl apply -f k8s/crunchydata/jobs/db-init-job.yaml
kubectl -n bank-app logs job/db-init-job -f
```

Bu Job idempotent'tir ve demo veri eklemez.

## Migration

Migration Job'ları sadece `bankapp` schema'sını taşır. Operator'a ait PgBouncer
ve audit gibi iç objeler taşınmaz.

Migration öncesi:

- iki operator kurulu olmalı
- hedef PostgreSQL cluster çalışıyor olmalı
- yazma gelmemesi için backend `replicas=0` yapılmalı
- iki generated pguser Secret içinde `uri` key'i olmalı

Percona'dan CrunchyData'ya:

```bash
kubectl apply -f k8s/crunchydata/crunchy-postgres-cluster.yaml
kubectl -n bank-app scale deployment bankbackend --replicas=0
kubectl apply -f k8s/migrate/percona-to-crunchy-job.yaml
kubectl -n bank-app wait --for=condition=complete job/db-migrate-p2c --timeout=600s
kubectl apply -f k8s/crunchydata/bankbackend.yaml
```

CrunchyData'dan Percona'ya:

```bash
kubectl apply -f k8s/percona/percona-postgres-cluster.yaml
kubectl -n bank-app scale deployment bankbackend --replicas=0
kubectl apply -f k8s/migrate/crunchy-to-percona-job.yaml
kubectl -n bank-app wait --for=condition=complete job/db-migrate-c2p --timeout=600s
kubectl apply -f k8s/percona/bankbackend.yaml
```

## Doğrulama

```bash
kubectl -n bank-app get all
kubectl -n bank-app get secrets
kubectl -n bank-app port-forward svc/bankbackend 18080:80
curl http://127.0.0.1:18080/api/Musterilers/Istatistik
```

Sistemde aynı anda tek `bankbackend` Deployment bulunmalıdır. Operator yolu
değiştirirken aynı Deployment farklı generated Secret okuyacak şekilde
güncellenir.

## Lisans

MIT License. Detaylar için `LICENSE` dosyasına bakın.

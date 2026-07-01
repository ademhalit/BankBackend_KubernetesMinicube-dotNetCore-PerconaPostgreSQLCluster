# Kubernetes ve PostgreSQL Operator ile BankBackend

BankBackend, ASP.NET Core ile yazılmış basit bir banka backend uygulamasıdır.
Bu sürümde uygulama Docker image olarak paketlenir, Kubernetes üzerinde çalışır
ve PostgreSQL tarafı bir PostgreSQL Operator ile yönetilir.

## Özellikler

Müşteriler sisteme giriş yapabilir, birden fazla banka hesabı açabilir,
bakiyelerini ve hesap işlem geçmişlerini görüntüleyebilir. Kendi hesapları
arasında veya başka müşterilerin hesaplarına para transferi yapabilirler.
Transfer işlemleri backend tarafında atomik olarak yürütülür; bakiye güncelleme
ve işlem kaydı birlikte başarılı olur veya birlikte geri alınır.

Veritabanı tarafında da iş mantığı vardır. 50.000 üzerindeki transferlerde
PostgreSQL trigger'ı çalışır, ilgili veritabanı fonksiyonu çağrılır ve işlem
`bankapp.risk_masasi` tablosuna şüpheli işlem olarak kaydedilir.

Yöneticiler sistemdeki tüm müşterileri ve hesapları görebilir, toplam para ve
işlem sayılarını PostgreSQL stored function üzerinden görüntüleyebilir ve
şüpheli işlem kayıtlarını inceleyebilir.

Altyapı tarafında proje şunları içerir:

- ASP.NET Core backend için Kubernetes Deployment ve Service
- Operator ile yönetilen PostgreSQL cluster
- PgBouncer bağlantı endpoint'i
- pgBackRest repository storage
- İlk kurulumda çalışan Percona `databaseInitSQL`
- Declarative fallback init Job
- Declarative örnek Seed 2 Job

## PostgreSQL Operator Seçimi

Projede iki alternatif PostgreSQL operator yolu bulunur:

- Percona PostgreSQL Operator: `k8s/percona-postgres-cluster.yaml`
- CrunchyData Postgres Operator: `k8s/crunchy/`

Aynı kurulum için bu yollardan sadece biri seçilmelidir. Percona PostgreSQL
Operator, Crunchy PostgreSQL operator mimarisine dayanan parçalar kullanır ve
arka planda Crunchy `PostgresCluster` kaynakları oluşturabilir. Bu yüzden küçük
bir Minikube cluster içinde iki operator'ü aynı anda kurmak bu proje için
önerilmez.

Varsayılan anlatım Percona yolu üzerindendir. CrunchyData alternatifi
`k8s/crunchy/README.md` içinde açıklanır.

## Kaynak Kod Neden Var?

Kubernetes manifestleri hazır Docker Hub image'ını kullanır. Kaynak kod yine de
repoda bulunur; böylece geliştiriciler uygulama mantığını inceleyebilir, yeni
özellik ekleyebilir ve gerekirse kendi backend image'larını build edip
yayınlayabilir.

## Veritabanı Modeli

Uygulama PostgreSQL içinde özel bir schema kullanır:

```text
bankapp
```

Uygulama tabloları `public` schema altında tutulmaz.

Ana tablolar:

- `bankapp.musteriler`
- `bankapp.hesaplar`
- `bankapp.islem_hareketleri`
- `bankapp.risk_masasi`

Veritabanı fonksiyonları:

- `bankapp.sp_GenelIstatistik()`
- `bankapp.fn_SupheliIslemKontrol()`

Trigger:

- `trg_SupheliIslem`

## Mimari

```text
Browser
  |
  v
bankbackend Service
  |
  v
bankbackend Deployment
  |
  v
bank-postgres-pgbouncer Service
  |
  v
Percona PostgreSQL Cluster
```

Backend veritabanı şifresini source code içinde tutmaz. Connection string
değerleri Percona Operator tarafından oluşturulan `bankapp-pguser` Secret
içinden alınır.

## Kurulum

Önce Percona PostgreSQL Operator kurulmalıdır:

```bash
kubectl create namespace postgres-operator --dry-run=client -o yaml | kubectl apply -f -
kubectl apply --server-side -n postgres-operator -f https://raw.githubusercontent.com/percona/percona-postgresql-operator/v2.9.0/deploy/bundle.yaml
```

Operator pod'unu kontrol edin:

```bash
kubectl get pods -n postgres-operator
```

PostgreSQL cluster'ı kurun:

```bash
kubectl apply -f k8s/percona-postgres-cluster.yaml
```

Bu manifest içinde hem `bank-db-bootstrap-sql` ConfigMap'i hem de
`bank-postgres` PerconaPGCluster tanımı bulunur. Percona Operator ilk cluster
initialize edilirken şu alanı okur:

```yaml
databaseInitSQL:
  name: bank-db-bootstrap-sql
  key: init.sql
```

Bu SQL ilk kurulumda `bankdb` database'ine bağlanır; schema, tablolar,
fonksiyonlar, trigger ve başlangıç seed verisini orada oluşturur.

Cluster durumunu kontrol edin:

```bash
kubectl get perconapgcluster -n postgres-operator
kubectl get pods -n postgres-operator
```

Backend'i deploy edin:

```bash
kubectl apply -f k8s/bankbackend.yaml
```

Minikube üzerinde uygulamayı açın:

```bash
minikube service bankbackend -n postgres-operator --url
```

Tarayıcıda verilen URL'nin `/index.html` sayfasını açın.

Başlangıç kullanıcıları:

```text
Admin:
TC: 99999999999
Şifre: 1111

Müşteri:
TC: 11111111111
Şifre: 1234
```

## Percona Init SQL Çalışmazsa

Cluster hazır olduğu halde `bankapp` tabloları oluşmadıysa safety-net Job
kullanılabilir:

```bash
kubectl apply -f k8s/db-init-job.yaml
kubectl logs -n postgres-operator job/bank-db-init -f
```

Bu dosyanın içinde hem ConfigMap hem Job vardır. Ekstra gizli
`kubectl create configmap` komutu gerekmez.

Bu Job reset aracı değildir. Sonradan eklenen müşteri, hesap, transfer veya
risk kayıtlarını silmez. Sadece base schema ve başlangıç seed verisini güvenli,
idempotent şekilde uygular.

## Seed 2

Ek örnek kullanıcılar için:

```bash
kubectl apply -f k8s/db-seed-2-job.yaml
kubectl logs -n postgres-operator job/bank-db-seed-2 -f
```

Bu manifest de kendi ConfigMap'ini içerir. İçindeki SQL özelleştirilerek başka
seed senaryoları için kullanılabilir.

## Manual Migration

Yeni bir schema değişikliği gerektiğinde SQL ve Job aynı YAML içinde tutulabilir.
Örnek:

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

Gerçek migration dosyasında `bankapp-pguser` Secret değerleri de environment
variable olarak eklenmelidir; örnek pattern için `k8s/db-init-job.yaml`
incelenebilir.

## Lisans

MIT License. Detaylar için `LICENSE` dosyasına bakın.

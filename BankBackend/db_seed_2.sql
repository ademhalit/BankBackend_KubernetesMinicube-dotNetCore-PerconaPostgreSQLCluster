INSERT INTO bankapp.musteriler (ad, soyad, tc_kimlik_no, sifre, rol)
VALUES
    ('Admin2', 'Kullanici', '88888888888', 'edee29f882543b956620b26d0ee0e7e950399b1c4222f5de05e06425b4c995e9', 'ADMIN'),
    ('Fatma', 'Kaya', '33333333333', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 'MUSTERI'),
    ('Mehmet', 'Celik', '44444444444', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 'MUSTERI'),
    ('Zeynep', 'Arslan', '55555555555', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 'MUSTERI')
ON CONFLICT (tc_kimlik_no) DO UPDATE SET
    ad = EXCLUDED.ad,
    soyad = EXCLUDED.soyad,
    sifre = EXCLUDED.sifre,
    rol = EXCLUDED.rol;

INSERT INTO bankapp.hesaplar (musteri_id, hesap_no, bakiye, aktif_mi)
SELECT musteri_id, 'TRBANK-ADMIN2-001', 0.00, TRUE
FROM bankapp.musteriler
WHERE tc_kimlik_no = '88888888888'
ON CONFLICT (hesap_no) DO UPDATE SET
    bakiye = EXCLUDED.bakiye,
    aktif_mi = EXCLUDED.aktif_mi;

INSERT INTO bankapp.hesaplar (musteri_id, hesap_no, bakiye, aktif_mi)
SELECT musteri_id, 'TRBANK-FATMA-001', 50000.00, TRUE
FROM bankapp.musteriler
WHERE tc_kimlik_no = '33333333333'
ON CONFLICT (hesap_no) DO UPDATE SET
    bakiye = EXCLUDED.bakiye,
    aktif_mi = EXCLUDED.aktif_mi;

INSERT INTO bankapp.hesaplar (musteri_id, hesap_no, bakiye, aktif_mi)
SELECT musteri_id, 'TRBANK-MEHMET-001', 75000.00, TRUE
FROM bankapp.musteriler
WHERE tc_kimlik_no = '44444444444'
ON CONFLICT (hesap_no) DO UPDATE SET
    bakiye = EXCLUDED.bakiye,
    aktif_mi = EXCLUDED.aktif_mi;

INSERT INTO bankapp.hesaplar (musteri_id, hesap_no, bakiye, aktif_mi)
SELECT musteri_id, 'TRBANK-ZEYNEP-001', 30000.00, TRUE
FROM bankapp.musteriler
WHERE tc_kimlik_no = '55555555555'
ON CONFLICT (hesap_no) DO UPDATE SET
    bakiye = EXCLUDED.bakiye,
    aktif_mi = EXCLUDED.aktif_mi;

-- Demo/admin verileri. Bu dosya tekrar calistirilabilir olacak sekilde yazildi.
INSERT INTO bankapp.musteriler (ad, soyad, tc_kimlik_no, sifre, rol)
VALUES
    ('Admin', 'Kullanici', '99999999999', '0ffe1abd1a08215353c233d6e009613e95eec4253832a761af28ff37ac5a150c', 'ADMIN'),
    ('Ahmet', 'Yilmaz', '11111111111', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 'MUSTERI'),
    ('Ayse', 'Demir', '22222222222', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 'MUSTERI')
ON CONFLICT (tc_kimlik_no) DO UPDATE SET
    ad = EXCLUDED.ad,
    soyad = EXCLUDED.soyad,
    sifre = EXCLUDED.sifre,
    rol = EXCLUDED.rol;

INSERT INTO bankapp.hesaplar (musteri_id, hesap_no, bakiye, aktif_mi)
SELECT musteri_id, 'TRBANK-ADMIN-001', 0.00, TRUE
FROM bankapp.musteriler
WHERE tc_kimlik_no = '99999999999'
ON CONFLICT (hesap_no) DO UPDATE SET
    bakiye = EXCLUDED.bakiye,
    aktif_mi = EXCLUDED.aktif_mi;

INSERT INTO bankapp.hesaplar (musteri_id, hesap_no, bakiye, aktif_mi)
SELECT musteri_id, 'TRBANK-AHMET-001', 100000.00, TRUE
FROM bankapp.musteriler
WHERE tc_kimlik_no = '11111111111'
ON CONFLICT (hesap_no) DO UPDATE SET
    bakiye = EXCLUDED.bakiye,
    aktif_mi = EXCLUDED.aktif_mi;

INSERT INTO bankapp.hesaplar (musteri_id, hesap_no, bakiye, aktif_mi)
SELECT musteri_id, 'TRBANK-AYSE-001', 25000.00, TRUE
FROM bankapp.musteriler
WHERE tc_kimlik_no = '22222222222'
ON CONFLICT (hesap_no) DO UPDATE SET
    bakiye = EXCLUDED.bakiye,
    aktif_mi = EXCLUDED.aktif_mi;

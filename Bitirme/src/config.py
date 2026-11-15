
# ==========================================================
# FlightAI - Sentetik Veri Üretim Ayarları
# Sprint 1 - config.py
# ==========================================================

# 1. GENEL AYARLAR

RANDOM_SEED = 42

# İlk geliştirme ortamı
NUM_USERS = 3000
NUM_ROUTES = 10

# Veri üretim dönemi
START_DATE = "2024-01-01"
END_DATE = "2025-12-31"

# Train / Validation / Test ayrımı
TRAIN_END = "2025-06-30"
VALIDATION_END = "2025-09-30"


# ==========================================================
# 2. KULLANICI AYARLARI
# ==========================================================

# Kullanıcıların yaşadıkları şehirler
HOME_CITIES = [
    "Istanbul",
    "Ankara",
    "Izmir"
]

HOME_CITY_PROBABILITIES = [0.60, 0.25, 0.15]

# Kullanıcının yaşadığı şehirden başlayan rota seçme eğilimi
HOME_CITY_ROUTE_PROBABILITY = 0.75


# Gizli kullanıcı tipleri ve dağılımları
USER_TYPES = {
    "Budget": 0.35,
    "Business": 0.20,
    "Family": 0.30,
    "Premium": 0.15
}

# 24 aylık seyahat sayısı aralıkları
TRIP_FREQUENCY = {
    "Budget": (2, 5),
    "Business": (15, 40),
    "Family": (3, 8),
    "Premium": (6, 20)
}


# ==========================================================
# 3. HAVAYOLU AYARLARI
# ==========================================================

AIRLINES = [
    "FullService",
    "LowCost",
    "MidRange"
]

# Sıralama AIRLINES listesiyle aynıdır.
AIRLINE_PREFERENCES = {
    "Budget": [0.10, 0.65, 0.25],
    "Business": [0.40, 0.20, 0.40],
    "Family": [0.15, 0.50, 0.35],
    "Premium": [0.70, 0.10, 0.20]
}

# Havayolu fiyat çarpanları
AIRLINE_PRICE_MULTIPLIERS = {
    "FullService": 1.30,
    "LowCost": 0.80,
    "MidRange": 1.00
}


# ==========================================================
# 4. ROTA AYARLARI
# ==========================================================

ROUTE_GROUPS = {
    "domestic_high": [
        ("Istanbul", "Ankara"),
        ("Istanbul", "Izmir"),
        ("Istanbul", "Antalya")
    ],

    "domestic_medium": [
        ("Ankara", "Izmir"),
        ("Ankara", "Antalya"),
        ("Istanbul", "Trabzon"),
        ("Izmir", "Antalya")
    ],

    "international_near": [
        ("Istanbul", "Berlin"),
        ("Istanbul", "Athens")
    ],

    "international_long": [
        ("Istanbul", "NewYork")
    ]
}

# Uçuş tekliflerinin rota gruplarına dağılımı
ROUTE_GROUP_PROBABILITIES = {
    "domestic_high": 0.50,
    "domestic_medium": 0.30,
    "international_near": 0.15,
    "international_long": 0.05
}


# Rotaların talep türleri
ROUTE_DEMAND_TYPES = {
    ("Istanbul", "Ankara"): "business",
    ("Istanbul", "Izmir"): "mixed",
    ("Istanbul", "Antalya"): "leisure",
    ("Ankara", "Izmir"): "business",
    ("Ankara", "Antalya"): "leisure",
    ("Istanbul", "Trabzon"): "mixed",
    ("Izmir", "Antalya"): "leisure",
    ("Istanbul", "Berlin"): "mixed",
    ("Istanbul", "Athens"): "leisure",
    ("Istanbul", "NewYork"): "mixed"
}


# Rota bazlı temel fiyatlar (TL)
# Economy sınıfı için referans fiyatlardır.
ROUTE_BASE_PRICES = {
    ("Istanbul", "Ankara"): 1500,
    ("Istanbul", "Izmir"): 1700,
    ("Istanbul", "Antalya"): 2000,
    ("Ankara", "Izmir"): 1800,
    ("Ankara", "Antalya"): 2000,
    ("Istanbul", "Trabzon"): 2200,
    ("Izmir", "Antalya"): 1600,
    ("Istanbul", "Berlin"): 4500,
    ("Istanbul", "Athens"): 3500,
    ("Istanbul", "NewYork"): 15000
}


# ==========================================================
# 5. UÇUŞ ÖZELLİKLERİ
# ==========================================================

# Aktarma seçenekleri
STOPS = [0, 1, 2]

# Başlangıç dağılımı
STOPS_PROBABILITIES = [0.70, 0.25, 0.05]


# Uçuş sınıfına göre fiyat çarpanları
CLASS_PRICE_MULTIPLIERS = {
    "Economy": 1.00,
    "Business": 2.50
}


# ==========================================================
# 6. SEZON VE TALEP FİYATLANDIRMASI
# ==========================================================

SUMMER_MONTHS = [6, 7, 8]

# Rota talep türüne göre fiyat çarpanları
DEMAND_PRICE_MULTIPLIERS = {
    "business": {
        "weekday": 1.15,
        "weekend": 0.95
    },

    "leisure": {
        "summer": 1.30,
        "normal": 1.00
    },

    "mixed": {
        "summer": 1.15,
        "normal": 1.00
    }
}


# ==========================================================
# 7. ERKEN / GEÇ REZERVASYON FİYATLANDIRMASI
# ==========================================================

DAYS_LEFT_PRICE_MULTIPLIERS = {
    "early": 1.00,        # 30 gün ve üzeri
    "medium": 1.15,       # 7-29 gün
    "last_minute": 1.35   # 0-6 gün
}


# ==========================================================
# 8. RASTGELE FİYAT DEĞİŞKENLİĞİ
# ==========================================================

# Fiyatlara +/- %10 değişkenlik eklenir.
PRICE_NOISE_RANGE = (0.90, 1.10)


# ==========================================================
# 9. VERİ ÜRETİMİ İÇİN KONTROLLER
# ==========================================================

assert sum(USER_TYPES.values()) == 1.0

assert abs(sum(HOME_CITY_PROBABILITIES) - 1.0) < 1e-9

assert abs(sum(STOPS_PROBABILITIES) - 1.0) < 1e-9

assert abs(sum(ROUTE_GROUP_PROBABILITIES.values()) - 1.0) < 1e-9

for preferences in AIRLINE_PREFERENCES.values():
    assert abs(sum(preferences) - 1.0) < 1e-9

ALL_ROUTES = [
    route
    for routes in ROUTE_GROUPS.values()
    for route in routes
]

assert len(ALL_ROUTES) == NUM_ROUTES
assert len(set(ALL_ROUTES)) == NUM_ROUTES
assert set(ALL_ROUTES) == set(ROUTE_BASE_PRICES)
assert set(ALL_ROUTES) == set(ROUTE_DEMAND_TYPES)

## havayolları rota segment dağılımı
AIRLINE_ROUTE_PROBABILITIES = {
    "domestic_high": [0.30, 0.40, 0.30],
    "domestic_medium": [0.25, 0.45, 0.30],
    "international_near": [0.40, 0.35, 0.25],
    "international_long": [0.75, 0.05, 0.20]
}
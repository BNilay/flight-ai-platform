import numpy as np
import pandas as pd
import config


def generate_users(num_users, rng):

    user_ids = [f"U{i}" for i in range(1, num_users + 1)]

    cities = rng.choice(
        config.HOME_CITIES,
        size=num_users,
        p=config.HOME_CITY_PROBABILITIES
    )

    birth_dates = pd.to_datetime(
        rng.integers(
            pd.Timestamp("1959-01-02").value,
            pd.Timestamp("2006-01-02").value,
            size=num_users,
            dtype=np.int64
        )
    ).normalize()

    signup_dates = pd.to_datetime(
        rng.integers(
            pd.Timestamp("2023-01-01").value,
            pd.Timestamp("2024-01-01").value,
            size=num_users,
            dtype=np.int64
        )
    ).normalize()

    users_df = pd.DataFrame({
        "user_id": user_ids,
        "birth_date": birth_dates,
        "home_city": cities,
        "signup_date": signup_dates
    })

    return users_df


def generate_route(rng):

    route_group = rng.choice(
        list(config.ROUTE_GROUPS.keys()),
        p=list(config.ROUTE_GROUP_PROBABILITIES.values())
    )

    routes = config.ROUTE_GROUPS[route_group]

    route_index = rng.integers(0, len(routes))

    return routes[route_index]

def generate_airline(route, rng):

    route_group = None

    for group, routes in config.ROUTE_GROUPS.items():
        if route in routes:
            route_group = group
            break

    if route_group is None:
        raise ValueError(f"Tanımsız rota: {route}")

    airline = rng.choice(
        config.AIRLINES,
        p=config.AIRLINE_ROUTE_PROBABILITIES[route_group]
    )

    return airline


## dosyayı doğrudan çalıştırdığımızda test kodlarımız çalışır
if __name__ == "__main__":
    rng = np.random.default_rng(config.RANDOM_SEED)

    users_df = generate_users(config.NUM_USERS, rng)

    print(users_df)
    print("Kullanıcı sayısı:", len(users_df))
    print("Tekrarlanan ID:", users_df["user_id"].duplicated().sum())
    print("Eksik değerler:")
    print(users_df.isnull().sum())

    print("\nŞehir dağılımı:")
    print(users_df["home_city"].value_counts(normalize=True) * 100)

    print("\n Örnek uçuş rotaları:")

    print("\nÖrnek rota ve havayolları:")

    for i in range(10):
        route = generate_route(rng)
        airline = generate_airline(route, rng)

        print(route, "-", airline)
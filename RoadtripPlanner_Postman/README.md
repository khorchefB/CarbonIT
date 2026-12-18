# Roadtrip Planner - Smoke tests Postman

Collection minimale : 5 requêtes, 10 blocs de test. Basée sur les controllers et DTOs de CarbonIT.zip.

1. Depuis la racine de CarbonIT, lancer `docker compose up --build` et attendre que l'API soit disponible.
2. Importer les deux fichiers JSON dans Postman et sélectionner l'environnement `Roadtrip Planner - Smoke Local`.
3. Lancer la collection complète dans l'ordre, avec une seule itération.

| Méthode | Route | Statut |
| --- | --- | --- |
| GET | /api/countries?page=1&pageSize=10 | 200 |
| PUT | /api/roadtrip | 200 |
| POST | /api/roadtrip/countries | 200 |
| DELETE | /api/roadtrip/countries/ESP | 204 |
| GET | /api/roadtrip | 200 |
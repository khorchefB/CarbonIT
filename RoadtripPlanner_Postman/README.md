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

Le PUT prépare le parcours et réinitialise l'itinéraire réservé `postman-smoke-roadtrip`. Le POST ajoute ESP, le DELETE le retire et le GET final relit FRA. Le parcours est rejouable séquentiellement, sans accumuler de nouveaux utilisateurs. Il laisse un itinéraire de test contenant FRA. Ne pas utiliser un identifiant réel ni exécuter contre une base de production. Pour des exécutions concurrentes, choisir des identifiants de test différents. Les requêtes d'écriture individuelles supposent le contexte du parcours.

Exécution facultative sans compte Postman, avec Node.js et Newman :

```powershell
npx --yes newman run RoadtripPlanner.Smoke.postman_collection.json -e Local.Smoke.postman_environment.json
```

Les tests métier, erreurs, concurrence, rollback et contraintes SQL restent dans xUnit. Aucun changement de l'application ou des tests existants. JSON et syntaxe JavaScript vérifiés localement ; exécution HTTP non réalisée.

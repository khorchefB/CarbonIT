# Roadtrip Planner

API REST de planification de voyages — exercice Carbon IT. .NET 10 LTS, EF Core, PostgreSQL 17.

## Lancement et configuration

Prérequis : Docker avec Compose v2, ports 8080 et 5432 libres, accès aux registres publics et à NuGet. Aucun compte ni clé externe.

```bash
docker compose up --build
```

Compose démarre PostgreSQL, exécute les tests sur une base isolée puis lance l'API si les tests réussissent. Au démarrage, EF Core applique les migrations et importe les 50 pays du JSON fourni si le catalogue est vide.

- API : http://localhost:8080 ; OpenAPI : `/openapi/v1.json` ; healthcheck HTTP : `/health`.
- Connexion : `src/RoadtripPlanner.Api/appsettings.json`, surcharge via `ConnectionStrings__Roadtrip` (fournie par Compose). Identifiants de démonstration uniquement.
- Arrêt : `docker compose down` (données conservées) ; `-v` efface les volumes.
- Sans tests : `docker compose -f compose.deploy.yaml up --build` (ne pas lancer les deux configurations simultanément).

## Endpoints

Header `X-User-ID` obligatoire sur les routes Roadtrip (ex. `alice`).

| Verbe | Route | Entrée | Succès |
|---|---|---|---|
| GET | `/api/countries?page=1&pageSize=10` | Pagination (taille 1–100) | 200 |
| GET | `/api/roadtrip` | Header | 200 |
| PUT | `/api/roadtrip` | `{"countries":["FRA","ESP"]}` | 200 |
| POST | `/api/roadtrip/countries` | `{"cca3":"ITA"}` | 200 |
| DELETE | `/api/roadtrip/countries/{countryCode}` | Code pays | 204 |
| GET | `/health` | — | 200 |

Pagination : `items`, `page`, `pageSize`, `totalCount`, `totalPages`. Exemple Roadtrip : `{"countries":[{"cca3":"FRA","order":1}]}`. Voir `RoadtripPlanner.http` pour les requêtes.

## Tests

```bash
docker compose run --rm --build tests
```

Avec le SDK .NET 10 et Docker actif : `dotnet test RoadtripPlanner.slnx` ou Explorateur de tests Visual Studio 2026. xUnit et Moq pour les tests unitaires ; WebApplicationFactory et PostgreSQL réel pour l'intégration. Testcontainers fournit une base isolée hors Compose. `ROADTRIP_TEST_CONNECTION_STRING` doit désigner uniquement une base de test. Collection Postman facultative : `RoadtripPlanner_Postman/`.

## Choix et compromis

- **Architecture :** Clean Architecture, DDD léger (`Roadtrip`, `CountryCode`), CQRS sans MediatR. Mappings manuels et repository centré sur l'agrégat, réutilisé en lecture et en écriture pour limiter la complexité.
- **Persistance :** contraintes PostgreSQL et transaction EF Core pour préserver l'intégrité de l'itinéraire. Pas de versionnement optimiste : des écritures simultanées peuvent entrer en conflit ou écraser une modification. Seed sur catalogue vide, avec JSON fiable et une seule instance d'initialisation.
- **HTTP :** 200 retourne la représentation ; 204 confirme la suppression, même si le pays est absent ; 400 pour entrée invalide, 422 pour pays inconnu, 409 pour doublon, 500 pour erreur inattendue sans détail technique. Itinéraire absent retourné vide, doublons interdits, ordre à partir de 1.
- **Isolation :** filtrage par `X-User-ID` et `Cache-Control: no-store`. L'identité déclarée imposée par le sujet ne constitue pas une authentification réelle.

### Ce que je ferais avec plus de temps

- Authentification OIDC/JWT, autorisation, HTTPS et gestion des secrets.
- Étudier le mapping EF direct du domaine et les mises à jour différentielles ; concurrence optimiste avec ETag/If-Match si nécessaire.
- Fiabiliser le seed concurrent/partiel (`UseSeeding`/`UseAsyncSeeding`), déporter les migrations dans le pipeline et harmoniser la configuration Docker/NuGet.
- Compléter OpenAPI, ajouter une interface interactive, readiness PostgreSQL, logs structurés et métriques.
- CI avec tests automatisés et audit NuGet ; mutualiser les fixtures, tester les erreurs 500 et la charge.

## Usage de l'IA

ChatGPT : analyse du sujet, comparaison des architectures, génération et refactoring du code, des tests, de Docker et du README. Les choix ont été revus au fil des échanges (suppression du versionnement et des abstractions inutiles, simplification du seed, des repositories et de Postman). Contrôles statiques des contrats, du catalogue et des références. Compilation et tests de cette dernière révision à confirmer sur le poste de développement.

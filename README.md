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

### Débogage local dans Visual Studio 2026

1. Démarrer Docker Desktop et arrêter les autres configurations Compose utilisant les ports 5432 ou 8080.
2. Dans Visual Studio, clic droit sur la solution > **Configurer les projets de démarrage**. Sélectionner le profil **Roadtrip Planner - Local API** et vérifier les actions :
   - `RoadtripPlanner.Database` : démarrer sans débogage, en première position.
   - `RoadtripPlanner.Api` : démarrer avec débogage.
3. Appuyer sur F5. PostgreSQL tourne dans Docker et l'API s'exécute localement sur `http://localhost:8080`.

Si le démarrage automatique échoue, lancer PostgreSQL manuellement depuis la racine de la solution :

```bash
docker compose down
docker compose -f compose.deploy.yaml down
docker compose -f compose.debug.yml up -d --wait
```

Une fois PostgreSQL disponible (`healthy`), sélectionner uniquement `RoadtripPlanner.Api` comme projet de démarrage et appuyer sur F5. En cas d'erreur, consulter la fenêtre **Sortie > Container Tools** de Visual Studio.

Arrêter la base de debug : `docker compose -f compose.debug.yml down` (données conservées).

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

### Codes de retour et erreurs

| HTTP | Code applicatif | Cas de figure |
|---|---|---|
| 200 OK | — | Consultation, ajout ou remplacement réussi ; itinéraire absent retourné vide. |
| 204 No Content | — | Suppression réussie, même si le pays est absent (idempotence). |
| 400 Bad Request | `INVALID_USER_HEADER` | Header `X-User-ID` absent, vide, multiple ou invalide. |
| 400 Bad Request | `INVALID_PAGINATION` | Page inférieure à 1 ou taille hors de l'intervalle 1–100. |
| 400 Bad Request | `INVALID_COUNTRY_CODE` | Code pays mal formé (ex. `F1A` au lieu de trois lettres ASCII). |
| 400 Bad Request | — | JSON invalide, champ obligatoire absent ou paramètre non numérique (validation ASP.NET Core). |
| 409 Conflict | `DUPLICATE_COUNTRY` | Ajout d'un pays déjà présent ou remplacement contenant des doublons. |
| 422 Unprocessable Entity | `UNKNOWN_COUNTRIES` | Ajout ou remplacement avec un code valide mais absent du catalogue (ex. `ZZZ`). |
| 500 Internal Server Error | `INTERNAL_ERROR` | Erreur inattendue, journalisée côté serveur sans exposer de détails techniques. |

Les erreurs traitées par `ApiExceptionHandler` utilisent `ProblemDetails` (`application/problem+json`). Exemple pour un doublon :

```json
{
  "title": "Duplicate country",
  "status": 409,
  "detail": "Country 'FRA' already exists in the roadtrip.",
  "code": "DUPLICATE_COUNTRY",
  "traceId": "identifiant-de-trace"
}
```

Les erreurs de validation automatique ASP.NET Core utilisent `ValidationProblemDetails` avec un dictionnaire `errors`, sans code applicatif personnalisé garanti. Le `traceId` facilite le diagnostic. Les erreurs 409 et 422 ne modifient pas l'itinéraire existant.

## Tests

### Tests automatisés (.NET)

82 cas de test déclarés :

| Projet | Cas | Périmètre |
|---|---:|---|
| `Domain.UnitTests` | 25 | Invariants et comportements métier (xUnit) |
| `Application.UnitTests` | 17 | Commands et Queries (xUnit, Moq) |
| `IntegrationTests` | 40 | API HTTP, persistance, isolation, contraintes SQL et rollback (xUnit, WebApplicationFactory, PostgreSQL) |

Les tests sont exécutés automatiquement par `docker compose up --build`. Pour les lancer seuls :

```bash
docker compose run --rm --build tests
```

Avec le SDK .NET 10 et Docker actif : Explorateur de tests Visual Studio 2026 ou `dotnet test` en ciblant chaque projet `.csproj` de tests. Testcontainers fournit une base isolée hors Compose. `ROADTRIP_TEST_CONNECTION_STRING`, si définie, doit désigner uniquement une base de test.

### Collection Postman (facultative)

Le dossier [`RoadtripPlanner_Postman/`](RoadtripPlanner_Postman/) contient une collection de smoke tests couvrant les 5 endpoints métier (GET pays, GET/PUT itinéraire, POST/DELETE pays), avec 10 blocs de test vérifiant les statuts HTTP et les contrats de réponse. Les règles métier restent couvertes par xUnit.

1. Démarrer l'API sur `http://localhost:8080`.
2. Importer `RoadtripPlanner.Smoke.postman_collection.json` et `Local.Smoke.postman_environment.json` dans Postman.
3. Sélectionner l'environnement **Roadtrip Planner - Smoke Local** et lancer la collection complète dans l'ordre avec **Run collection**.

Le parcours utilise un itinéraire de test dédié. Exécuter uniquement sur une base locale ou de test. Voir le [guide Postman](RoadtripPlanner_Postman/README.md) pour l'exécution facultative avec Newman.

## Choix et compromis

- **Architecture :** Clean Architecture, DDD léger (`Roadtrip`, `CountryCode`), CQRS sans MediatR. Mappings manuels et repository centré sur l'agrégat, réutilisé en lecture et en écriture pour limiter la complexité.
- **Persistance :** contraintes PostgreSQL et transaction EF Core pour préserver l'intégrité de l'itinéraire. Seed sur catalogue vide, avec JSON fiable et une seule instance d'initialisation.
- **HTTP :** contrats explicites, erreurs `ProblemDetails` et suppression idempotente. Doublons interdits, ordre des pays à partir de 1.
- **Isolation :** filtrage par `X-User-ID` et `Cache-Control: no-store`. L'identité déclarée imposée par le sujet ne constitue pas une authentification réelle.

## Pistes d'évolution

- **Sécurité :** authentification JWT, autorisation fondée sur l'identité authentifiée.
- **Persistance :** optimiser les accès à la base de données en enregistrant uniquement les pays ajoutés, supprimés ou dont la position a changé.
- **API et observabilité :**ajouter des logs structurés, des métriques et un healthcheck vérifiant la disponibilité de PostgreSQL.
- **CI/CD :** automatiser la compilation, les tests, l'analyse des vulnérabilités et le déploiement.
- **Documentation :** enrichir les contrats OpenAPI et proposer une interface interactive Swagger UI.
 
Ces évolutions répondraient à des besoins de production ; elles ne sont pas indispensables au périmètre actuel.

## Usage de l'IA

ChatGPT : analyse du sujet, comparaison des architectures, génération et refactoring du code, des tests, de Docker et du README. Les choix ont été revus au fil des échanges (suppression du versionnement et des abstractions inutiles, simplification du seed, des repositories et de Postman). Contrôles statiques des contrats, du catalogue et des références. Compilation et tests de cette dernière révision à confirmer sur le poste de développement.

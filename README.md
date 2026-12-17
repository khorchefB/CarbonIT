# Roadtrip Planner — .NET 10

API REST de planification de voyage, exercice technique Carbon IT. Monolithe à quatre couches, PostgreSQL, CQRS léger sans MediatR, domaine encapsulé. Les 50 pays de l'annexe sont embarqués dans le projet Infrastructure. Aucun compte externe ni clé d'API requis.

## Démarrage (une commande)

Prérequis : Docker Desktop (conteneurs Linux) ou Docker Engine + Compose v2 ; accès aux registres publics et à NuGet pour le premier build. Port local 8080 disponible (et 5432 si le port DB reste publié).

```bash
docker compose up --build
```

Compose démarre PostgreSQL applicatif et PostgreSQL de test séparément. Le service `tests` compile et exécute tous les tests ; l'API ne démarre que si les tests réussissent. Les migrations EF et l'initialisation idempotente du catalogue sont réalisées au démarrage avant l'écoute HTTP. Le volume `roadtrip-data` conserve les données applicatives ; la base de test est temporaire.

- API : http://localhost:8080
- OpenAPI JSON : http://localhost:8080/openapi/v1.json
- Health : http://localhost:8080/health
- Arrêt : `docker compose down` (conserve les données applicatives).
- Réinitialisation destructive locale : `docker compose down -v`.

Pour exécuter uniquement les tests avec un code de sortie exploitable en CI :

```bash
docker compose run --rm --build tests
```

## Déploiement de l’API et de PostgreSQL uniquement

Pour démarrer l’application sans exécuter la suite de tests :

```bash
docker compose -f compose.deploy.yaml up -d --build
```

Ce fichier utilise le même Dockerfile (cible `api`), PostgreSQL 17 et le volume `roadtrip-data`. Les ports 8080 et 5432 sont accessibles uniquement depuis la machine locale. Les migrations et le seed sont exécutés automatiquement par l’API. Ne pas démarrer les deux configurations Compose simultanément : elles utilisent les mêmes ports et les mêmes noms de services pour un même projet Compose.

- API : http://localhost:8080/api/countries
- OpenAPI : http://localhost:8080/openapi/v1.json
- Arrêt (données conservées) : `docker compose -f compose.deploy.yaml down`
- Le mot de passe de démonstration `roadtrip_dev` peut être remplacé via la variable `ROADTRIP_DB_PASSWORD` dans un fichier `.env` local (ignoré par Git). PostgreSQL n’applique le mot de passe d’initialisation que lors de la création d’un volume neuf ; changer la variable ne modifie pas un mot de passe déjà enregistré dans une base existante. Pour un déploiement sécurisé hors poste local, prévoir la gestion des secrets, HTTPS et une authentification réelle.

Le fichier `.gitignore` exclut les artefacts .NET, les caches IDE, les résultats des tests et les fichiers de configuration secrets ; les migrations, les sources et les fichiers de configuration partagés restent versionnés. Le `.dockerignore` exclut également les fichiers secrets locaux du contexte de construction.

## Développement local — Visual Studio 2026 (Windows)

Prérequis : Visual Studio 2026 (18.0 ou supérieur), charge de travail **ASP.NET et développement web**, SDK .NET 10 stable, Docker Desktop en mode conteneurs Linux. Le fichier `.vsconfig` permet d'importer la charge de travail dans Visual Studio Installer. Les ports 5432 et 8080 doivent être disponibles.

1. Décompresser l'archive et ouvrir `RoadtripPlanner.slnx` (format de solution natif .NET 10).
2. Démarrer Docker Desktop. Dans un terminal à la racine, exécuter `scripts\start-db.cmd` (ou `docker compose up -d --wait db`). Seul PostgreSQL applicatif démarre ; ne pas lancer le Compose complet simultanément avec le débogage local sur le port 8080.
3. Dans Visual Studio, sélectionner le profil de solution **Roadtrip Planner - Local API**. S'il n'apparaît pas, clic droit sur `RoadtripPlanner.Api` > Définir comme projet de démarrage, puis choisir le profil `RoadtripPlanner.Api` dans la barre d'outils.
4. Compiler (`Ctrl+Maj+B`), puis lancer avec `F5`. Le navigateur ouvre http://localhost:8080/openapi/v1.json. Les migrations et le seed sont effectués automatiquement avant l'écoute HTTP.
5. Ouvrir `RoadtripPlanner.http` et utiliser les commandes Envoyer la requête ; les adresses correspondent au profil local. Le healthcheck est http://localhost:8080/health.

Le lancement local utilise Kestrel (pas IIS Express), HTTP sur localhost et le profil `Development`. Aucun certificat HTTPS n'est nécessaire pour cette démonstration locale. La chaîne de connexion par défaut reste dans `src/RoadtripPlanner.Api/appsettings.json`. Surcharge possible via `ConnectionStrings__Roadtrip` ; mot de passe de démonstration uniquement.

### Tests dans Visual Studio

- Ouvrir **Test > Explorateur de tests**, compiler la solution si nécessaire et cliquer sur **Exécuter tous les tests**. Les trois projets de tests incluent l'adaptateur `xunit.runner.visualstudio` et `Microsoft.NET.Test.Sdk`.
- Les tests Domain et Application n'ont pas besoin de Docker. Les tests d'intégration démarrent un PostgreSQL isolé via Testcontainers ; Docker Desktop doit être actif, mais l'API locale et sa base ne sont pas nécessaires.
- Pour déboguer un test, clic droit > Déboguer. Pour exécuter depuis le terminal : `scripts\run-tests.cmd` ou `dotnet test RoadtripPlanner.slnx`.
- Arrêter la base locale avec `scripts\stop-db.cmd` (conserve les données). Si le port 5432 est occupé, modifier le port publié dans `compose.yaml` et la chaîne de connexion locale en conséquence.

Les versions NuGet restent centralisées dans `Directory.Packages.props` et le SDK est sélectionné via `global.json`. Les fichiers de configuration IDE ont été vérifiés statiquement ; le lancement effectif sous Visual Studio et les tests restent à valider sur Windows.

Pour les migrations suivantes, installer l'outil `dotnet-ef` 10.x puis lancer depuis la racine :

```bash
dotnet ef migrations add NomMigration --project src/RoadtripPlanner.Infrastructure --startup-project src/RoadtripPlanner.Api --output-dir Persistence/Migrations
```

## API et exemples

Le fichier `RoadtripPlanner.http` contient des requêtes exécutables depuis Visual Studio / Rider. Toutes les routes `/api/roadtrip et ses sous-routes` demandent exactement un `X-User-ID` (1 à 128 caractères ASCII alphanumériques, `-`, `_`, `.`, `@`). L'identifiant est opaque, sensible à la casse. Ne jamais le fournir dans le body.

| HTTP | Route | Entrée | Succès |
|---|---|---|---|
| GET | `/api/countries?page=1&pageSize=10` | query | 200 |
| GET | `/api/roadtrip` | header | 200 |
| PUT | `/api/roadtrip` | `{"countries":["FRA","ESP"]}` | 200 |
| POST | `/api/roadtrip/countries` | `{"cca3":"ITA"}` | 200 |
| DELETE | `/api/roadtrip/countries/{countryCode}` | header, code pays CCA3 (ex. ITA) | 204 |

```bash
curl 'http://localhost:8080/api/countries?page=1&pageSize=10'
curl -X PUT http://localhost:8080/api/roadtrip -H 'X-User-ID: alice' -H 'Content-Type: application/json' -d '{"countries":["FRA","ESP"]}'
curl -H 'X-User-ID: alice' http://localhost:8080/api/roadtrip
```

Exemple de réponse Roadtrip :

```json
{"countries":[{"cca3":"FRA","order":1},{"cca3":"ESP","order":2}]}
```

La pagination expose `items`, `page`, `pageSize`, `totalCount`, `totalPages`, avec tri stable par nom puis CCA3. Taille 1–100 ; une page hors plage retourne une liste vide. Le pays expose `name.common`, `cca3`, `capital` (tableau, éventuellement vide), `region`, `population`, `flag` (URL). Les valeurs du seed sont celles de l'annexe, pas celles de l'exemple API.

Erreurs applicatives : `ProblemDetails` avec `status`, `title`, `detail`, `code` et `traceId`. Les erreurs standard de model binding utilisent les ValidationProblemDetails d'ASP.NET Core. 400 pour entrée mal formée ou header invalide ; 422 pour pays absent du référentiel ; 409 pour doublon ou conflit concurrent ; 500 pour erreur inattendue, sans fuite de détails techniques.

## Architecture

Chaque couche applicative dispose d’un fichier `Global.cs` à la racine pour ses imports C# récurrents (`global using`). Les imports spécifiques et les alias restent locaux, et les imports implicites du SDK restent activés. Les projets de tests conservent leurs imports actuels.

```text
API (HTTP, composition, identité, erreurs)
  -> Application (commands/queries, ports de persistance)
     -> Domain (Roadtrip, CountryCode, invariants)
API -> Infrastructure (composition uniquement)
Infrastructure -> Application + Domain (EF, PostgreSQL, seed)
```

L’API reste le point de composition : `Program.cs` appelle `AddApplication()` (enregistrement explicite des cinq handlers CQRS dans `Application/DependencyInjection.cs`) et `AddInfrastructure(builder.Configuration)` (DbContext, repositories et seeder dans `Infrastructure/DependencyInjection.cs`). Les dépendances HTTP restent enregistrées dans l’API ; le Domain ne dépend pas du conteneur DI. Les handlers, repositories, DbContext et seeder restent scoped. Les abstractions Microsoft nécessaires sont référencées explicitement, avec leurs versions centralisées. La chaîne de connexion est lue lors de la configuration des options EF, pour conserver les surcharges de configuration des tests d’intégration.

Les contrats CQRS sont séparés dans `Application/Abstractions/Commands` (`ICommand`, `ICommandHandler`) et `Application/Abstractions/Queries` (`IQuery`, `IQueryHandler`). Chaque interface possède son propre fichier. Les ports de persistance disposent chacun de leur propre fichier dans `Application/Abstractions/Interfaces`. Tous les identifiants C# utilisent `CountryCode` / `countryCode` ; le champ JSON et la colonne SQL `cca3` restent inchangés pour respecter les contrats existants.

Lecture : handler → repository de l’entité → projection EF `AsNoTracking` → DTO. Écriture : handler → agrégat détaché → validation du catalogue → repository → transaction PostgreSQL. Une seule DB, modèles de lecture et d'écriture distincts. Pas de bus, de mediator, de service locator ni de repository générique.

Le référentiel est consultatif. Le Roadtrip est identifié par `user_id` (clé primaire). La table d'associations possède une clé `(user_id, cca3)`, une contrainte unique `(user_id, position)`, des FK et un contrôle de position positive. Les positions sont calculées à partir de la liste de l'agrégat. Les contraintes SQL sont une défense supplémentaire.

Le repository Roadtrip utilise un compare-and-swap de version et supprime/réinsère les associations dans la même transaction, après acquisition du verrou de ligne par mise à jour du parent. Première création : `INSERT ... ON CONFLICT DO NOTHING`. Une version périmée entraîne 409 ; aucune réécriture silencieuse de l'état. La lecture version + enfants est une seule requête. Le catalogue est fixe ; l'API ne permet pas de le modifier.

### Conventions de nommage et DTOs

Les types de transfert sont identifiés par le suffixe `Dto` (convention du projet, et non règle du compilateur) et un fichier par type. Les DTOs de l'Application (`Application/Dto`) restent indépendants de HTTP et de la sérialisation. Les contrats HTTP (`Api/Dto/Requests` et `Api/Dto/Responses`) portent les suffixes `RequestDto` et `ResponseDto` ; `ResponseMapper` traduit les DTOs applicatifs vers le contrat public. Les DTOs d'import (`Infrastructure/Dto`) isolent le JSON source. Les entités EF de `Persistence/Entities`, les commandes, les queries, les agrégats et les Value Objects ne sont pas renommés en DTOs : ils ont un rôle distinct. Les repositories suivent la convention `I<Entité>Repository` et `<Entité>Repository` (un contrat et une implémentation par entité : `ICountryRepository`/`CountryRepository` et `IRoadtripRepository`/`RoadtripRepository`). Les commandes chargent l’agrégat via `GetAsync`, les queries utilisent la projection `GetRoadtripDtoAsync` ; les deux chemins restent distincts sans dupliquer les repositories. Les commandes `AddCountryToRoadtripCommand` et `RemoveCountryFromRoadtripCommand` expriment leur intention métier. `.editorconfig` fournit des suggestions Roslyn pour la casse des types, les paramètres et le préfixe des interfaces.

Les noms C# privilégient la clarté : `CountryCode`, `CountryCodes`, `CommonName`, `Capitals`, `FlagUrl`, `Position`, `cancellationToken`, `dbContext`, `transaction`. PascalCase pour types et membres publics, camelCase pour paramètres et variables, préfixe I pour interfaces, suffixe Async pour les méthodes asynchrones. Le suffixe Dto est une convention choisie pour ce projet. Les interfaces et classes de repository suivent `IEntityRepository` et `EntityRepository` ; les instances (parametres, variables locales, champs et mocks) portent un nom explicite termine par `Repository`, par exemple `roadtripRepository` ou `_countryRepository`. Aucun ToString personnalisé dans les DTOs ; celui de CountryCode reste utile. Les noms JSON imposés (`cca3`, `capital`, `flag`, `order`, `name.common`, `countries`) sont conservés par `JsonPropertyName` aux frontières. La colonne SQL historique `cca3` et le fichier de données source restent inchangés ; aucune modification physique de schéma n'est recherchée.

Références : [conventions C#](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names), [Framework Design Guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/general-naming-conventions), [personnalisation JSON](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/customize-properties), [Clean Architecture](https://learn.microsoft.com/dotnet/standard/modern-web-apps-azure-architecture/common-web-application-architectures).


### Entités de persistance

Les exceptions personnalisées sont regroupées dans le dossier `Exception` de leur couche (`Domain`, `Application`, `Api`), à raison d’un fichier par exception. Le gestionnaire HTTP `ApiExceptionHandler` appartient à `Api/Exception`. `RoadtripConcurrencyException` reste dans `Application`, car elle fait partie du contrat du repository ; `Infrastructure` ne définit aucune exception personnalisée.

Les entités EF Core `Country`, `Roadtrip` et `RoadtripCountry` sont regroupées dans `Infrastructure/Persistence/Entities`, avec des noms fonctionnels. Le `Roadtrip` du domaine reste distinct du `Roadtrip` de persistance grâce à leurs namespaces. Les mappings explicites et le snapshot EF Core sont alignés ; les tables, les colonnes, les contraintes et la migration SQL initiale restent inchangées.

### Annulation des opérations asynchrones

Dans les signatures C# qui acceptent un `CancellationToken`, le paramètre `cancellationToken` est placé en dernier, conformément à [CA1068](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1068). Dans `CountriesController.GetCountriesAsync`, il est optionnel (`= default`) pour respecter les paramètres de pagination optionnels ; ASP.NET Core continue de fournir le jeton associé à la requête HTTP. Les valeurs de pagination par défaut restent `page=1` et `pageSize=10`. Les handlers et repositories transmettent le jeton aux opérations asynchrones annulables conformément à [CA2016](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca2016). Le domaine synchrone ne reçoit pas de jeton artificiellement. Les deux règles sont configurées en avertissement dans `.editorconfig`.

## Tests

```bash
# Tous les tests (Docker requis pour PostgreSQL Testcontainers)
dotnet test RoadtripPlanner.slnx
# Uniquement domaine
dotnet test tests/RoadtripPlanner.Domain.UnitTests
# Uniquement application (Moq)
dotnet test tests/RoadtripPlanner.Application.UnitTests
# Intégration réelle (PostgreSQL + HTTP)
dotnet test tests/RoadtripPlanner.IntegrationTests
```

- **Domain.UnitTests** : xUnit v3, aucun mock ; validation de CountryCode, égalité, encapsulation, ordre, invariants et atomicité du domaine.
- **Application.UnitTests** : xUnit + Moq (strict), vrais agrégats, ports simulés ; orchestration, absence d'écriture sur erreur, version attendue, cancellation token.
- **IntegrationTests/Infrastructure** : PostgreSQL 17 réel, migrations et seed, projections, pagination, contraintes SQL, rollback, concurrence optimiste, créations simultanées et relecture depuis un autre DbContext.
- **IntegrationTests/Api** : WebApplicationFactory, contrat JSON, isolation, headers, parcours CRUD, codes d'erreur et conflit concurrent HTTP.

### Lisibilité des tests d'intégration

Les tests d’intégration suivent Given / When / Then, avec des noms PascalCase `Given...When...Then...Async` sans underscore. Les préparations techniques et setups Moq sont privés ; les actions et résultats métier restent visibles. Les scénarios répétitifs sont paramétrés avec `[Theory]`. Les helpers de création des clients HTTP et de préparation des itinéraires ont été mutualisés. Le parcours des handlers réels est couvert par les tests HTTP : le test direct redondant de la couche Application a été retiré. L’isolation est vérifiée après chaque modification HTTP et les conflits de concurrence restent couverts par le repository réel et les requêtes HTTP synchronisées. Les tests de rollback, contraintes SQL, migrations et pagination restent distincts. Les contextes EF Core indépendants et les transactions restent explicites lorsqu’ils sont nécessaires à la validité du test.

### Organisation des tests unitaires Application

Les tests sont regroupés par fonctionnalité (`Countries`, `Roadtrips`), puis par cas d’utilisation (une classe de tests par handler). Chaque classe instancie uniquement son handler et les mocks nécessaires. La création d’un agrégat de test est mutualisée dans `Roadtrips/RoadtripTestData.cs`, sans état mutable partagé. Les trois projets de tests restent distincts : Domain et Application pour les tests unitaires, Integration pour les tests HTTP et PostgreSQL.

### Données et dépendances communes des tests

Les trois projets de tests partagent `tests/Common/TestData.cs` (fichier source lié aux projets) : codes pays nommés selon le métier, taille attendue du catalogue, identifiant unitaire et jeton non annulable. Les constantes sont `const` et le jeton est `static readonly`. Les dépendances réutilisées sont des champs privés `readonly` de classe : agrégat de test, mocks Moq, handlers, fixture, identifiant utilisateur généré par instance, clients HTTP et contexte/repository de catalogue. xUnit crée une instance de la classe pour chaque cas, ce qui empêche le partage d'état mutable entre tests ; les ressources possédées par l'instance sont libérées via `IAsyncDisposable`. Les variables spécifiques aux scénarios (résultats, exceptions, jeux de données particuliers et ressources distinctes pour les tests de concurrence ou les relectures depuis un nouveau DbContext) restent locales. Aucun état de test mutable n'est statique.

Une fixture PostgreSQL partagée utilise Testcontainers si aucune connexion dédiée n'est fournie. Compose fournit `ROADTRIP_TEST_CONNECTION_STRING` afin de ne pas monter le socket Docker dans le test runner. Ne jamais pointer cette variable vers une base de production. Les cas utilisent des identifiants aléatoires et les tests directs de contraintes annulent leurs transactions. Les tests de catalogue ne modifient pas les pays existants. Moq n'est pas utilisé pour simuler EF ou PostgreSQL dans les tests d'intégration : ce serait contre-productif pour vérifier leur comportement réel. Un test HTTP concurrent utilise Moq comme point de synchronisation : un port instrumenté délègue toutes ses lectures et écritures au vrai repository PostgreSQL, bloque les deux requêtes après lecture de la même version, puis vérifie un succès 200 et un conflit 409.

## Choix et compromis

- **DDD léger** : `Roadtrip` protège sa liste et ses invariants ; `CountryCode` normalise les CCA3. Le catalogue ne justifie pas un modèle riche. Clean Architecture isole le métier et rend les dépendances testables. Pas de MediatR : cinq cas d'utilisation, injection directe des handlers par constructeur dans les controllers (sans `[FromServices]` sur les actions) et signatures explicites.
- **Hypothèses fonctionnelles** : doublons interdits (non spécifié dans le sujet) ; ajout en fin de liste ; suppression absente idempotente ; GET d'un nouvel utilisateur retourne `countries: []` sans création ; PUT vide autorisé ; codes minuscules normalisés. L'ordre est 1-based. `POST` renvoie 200 avec l'itinéraire actualisé ; `PUT` 200 avec la représentation ; `DELETE` 204. 422 distingue un code valide mais inconnu d'une syntaxe invalide (400) ; 409 signale un conflit avec l'état courant.
- **Persistance** : remplacement atomique de la petite collection (au maximum 50 pays) plutôt qu'un diff complexe. Version optimiste pour éviter les pertes d'écriture. Seed en insert-only pour rendre les redémarrages sûrs. Les autres champs de l'annexe sont conservés dans le fichier source mais ne sont pas projetés, conformément au contrat demandé.
- **Sécurité** : le header imposé par l'exercice est une identité déclarée, pas une authentification ; changer sa valeur permet l'usurpation. L'isolation est garantie uniquement entre les identifiants déclarés. En production : OpenID Connect/JWT, identité authentifiée et autorisation. `Cache-Control: no-store` protège les représentations privées des caches HTTP.
- **Avec plus de temps** : pipeline CI, audit des packages, ETag/If-Match pour détecter les modifications faites depuis un ancien écran client, authentification, métriques, healthcheck DB, stratégie de migration hors démarrage, tests de charge et revue du comportement de concurrence au niveau HTTP.

## Usage de l'IA

ChatGPT a aidé à analyser le PDF, proposer l'architecture et générer le code, les tests, les scripts Docker et la documentation, puis à refactoriser les préparations techniques des tests d’intégration en méthodes privées, puis mutualiser les données de test immuables et les dépendances par instance de test. Le jeu de données a été extrait du PDF et vérifié par script (50 codes distincts). Le placement des paramètres CancellationToken a également été audité et corrigé, avec configuration des analyseurs CA1068/CA2016 et ajout de trois cas de régression HTTP pour la pagination par défaut. Les entités de persistance ont été renommées avec un vocabulaire fonctionnel, sans modifier le schéma relationnel. Les tests d’intégration ont ensuite été refactorisés en Given/When/Then, avec suppression des scénarios et helpers redondants et vérification renforcée de l’isolation HTTP. Les références de packages principales ont été consultées sur NuGet ; les fichiers ont fait l'objet de vérifications statiques. Le SDK .NET, Docker et l'accès NuGet n'étaient pas disponibles dans l'environnement de génération : aucune compilation, exécution de migrations ou exécution des tests n'a pu y être effectuée. Avant soumission, le candidat doit exécuter le projet, corriger les éventuels problèmes, relire les choix et compléter cette section avec ses vérifications réelles. Ne pas déclarer de résultats de tests non obtenus.

Voir `THIRD-PARTY-NOTICES.md` pour l'attribution des données REST Countries.

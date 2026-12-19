# TP4 - Architecture en couches, repository generique et Identity

## Etat du TP

La branche `Tp4` contient l'implementation ASP.NET Core MVC avec:

- deux DbContext metier (`ApplicationDbContext`, `RentalDbContext`);
- un DbContext Identity dedie (`AppIdentityDbContext`);
- un repository generique EF Core parametre par le contexte;
- `IMovieRepository` pour les requetes du catalogue;
- les services `IMovieService` et `IRentalService`;
- les roles `Admin` et `Customer`;
- l'inscription liee a la creation d'un `Customer`;
- les locations avec controle de concurrence sur `Movie.IsAvailable`;
- le controle de propriete de `Rental.Details`.

## Reponses aux questions

### Q1
Avec un seul parametre generique `IGenericRepository<T>`, un repository EF Core pourrait recevoir n'importe quel `DbContext`. Le conteneur ne sait pas lequel utiliser, surtout que `ApplicationDbContext` et `RentalDbContext` sont tous deux enregistres: on obtient une InvalidOperationException ou une resolution ambiguë selon l'implementation. La solution retenue utilise `IGenericRepository<T,TContext>` et `GenericRepository<T,TContext>`; ainsi le contexte est determine par un parametre de type, par exemple `IGenericRepository<Movie,ApplicationDbContext>`. Alternative: des repositories specifiques injectant directement le bon contexte (`IMovieRepository` injecte `ApplicationDbContext`). Cette derniere version est plus explicite pour les operations metier, mais les deux approches peuvent etre combinees.

### Q2
`SaveChangesAsync()` est place dans le repository pour les operations atomiques simples, et dans le service lorsqu'une operation coordonne plusieurs repositories ou plusieurs contextes. Dans ce TP, le service gere les deux bases pour un cas de location. Une unit of work serait utile si les entites partageaient une meme base: elle centraliserait les changements et garantirait une seule transaction.

### Q3
`IReviewRepository` ne peut pas heriter de `IGenericRepository<T>` d'EF Core sans changement d'architecture: les avis sont des documents MongoDB, pas des entites DbSet. Le repository Mongo expose ses propres methodes CRUD en utilisant `MongoDbContext`/MongoDB.Driver. Ce repository peut toutefois respecter la meme idee de decouplage.

### Q4
`Rental` appartient a `RentalDbContext` et `Movie` a `ApplicationDbContext`; EF Core ne peut pas traduire un join distribue en SQL. La strategie retenue fait une premiere requete sur les locations, puis une seconde requete sur les identifiants distincts de films (`Contains`), puis elle assemble les titres en memoire. Les deux listes sont chargees en une seule requete chacune. Un appel de film dans une boucle sur chaque location creerait un N+1; il est donc evite.

### Q5
Si `MovieService` est un singleton mais recoit des repositories/services/dependances `scoped`, DI peut lever une erreur captive dependency, ou maintenir un DbContext au-dela de sa requete HTTP. Le DbContext est alors partage entre plusieurs requetes et peut conserver des entites suivies stale, perdre l'isolation des operations et causer des conflits. `MovieService` reste donc en `Scoped`, comme ses DbContext.

### Q6
Identity est place dans `AppIdentityDbContext`, contexte tiers qui herite de `IdentityDbContext<ApplicationUser>`. `ApplicationDbContext` reste responsable du catalogue, `RentalDbContext` des clients et locations. Cette separation evite de melanger les comptes, les roles et les operations de metier, tout en permettant un `CustomerId` logique sans cle etrangere vers une autre base.

### Q7
Si `UseAuthorization()` est place avant `UseAuthentication()`, l'autorisation ne connait pas encore l'utilisateur du cookie. Les utilisateurs anonymes peuvent etre traites comme anonymes; les roles ne sont pas resolus. Les actions protegees peuvent alors rediriger ou retourner 401/403 de facon incorrecte. Dans ce projet, `UseAuthentication()` est donc appele avant `UseAuthorization()`.

### Q8
Les deux écritures sont indépendantes. Si la creation du client reussit puis celle du `ApplicationUser` echoue, il faut compenser: supprimer le client cree. Si elle échoue inversement, informer l'utilisateur qu'aucun compte n'est cree. La solution retenue compense automatiquement le client lorsque `UserManager.CreateAsync` echoue. Cette strategie donne un compte et un client valides ensemble, mais l'échec partiel peut subsister en cas d'arrêt brutal; une creation paresseuse du client à la premiere location serait une alternative, avec acceptation plus rapide de l'inscription mais un état utilisateur incomplet temporaire.

### Q9
Un utilisateur anonyme accedant a `[Authorize(Roles="Admin")]` reçoit habituellement une redirection 302 vers le chemin de connexion, puis 200 sur la page de connexion. Un utilisateur authentifie mais sans le role Admin reçoit 403 Forbidden. Il est deja connecte, donc il n'est pas redirige vers la connexion.

### Q10
Deux clients peuvent lire simultanément `Movie.IsAvailable == true` puis faire `SaveChanges` pour la positionner a `false`. Le premier verrouille la valeur; le second peut ecrire sur une ligne deja modifiee. La propriete `[ConcurrencyCheck]` est presente sur `Movie.IsAvailable`. Avec SQLite/EF Core, si la valeur initiale a change, `SaveChangesAsync` leve `DbUpdateConcurrencyException`. Le service retourne un message metier indiquant que le film vient d'être loué. Une relecture doit ensuite confirmer `false` avant toute seconde tentative.

### Q11
La faille initiale possible consiste a appeler `Details(id)` et lire directement une location par identifiant sans verifier son proprietaire. C'est une vulnérabilité **IDOR (Insecure Direct Object Reference / Broken Object Level Authorization)**. Elle est corrigee par `_rentals.GetRentalDetailsAsync(rentalId, customerId)`, qui exige que `Rental.CustomerId` corresponde au client connecté. Une location d'un autre client donne `NotFound`.

## SQL pour la pagination et ToQueryString

La requete de type "films disponibles d'un genre, tries et pagines" utilise:

```sql
SELECT m.*, g.*
FROM "Movies" AS m
INNER JOIN "Genres" AS g ON m."GenreId" = g."Id"
WHERE m."IsAvailable" = 1 AND m."GenreId" = @genreId
ORDER BY m."Name", g."Name"
LIMIT @take OFFSET @skip;
```

La syntaxe exacte peut etre enregistree depuis `IQueryable.ToQueryString()` dans `GetAvailableByGenreAsync`. `Skip()` apparait comme `OFFSET`, `Take()` comme `LIMIT` dans SQLite.

Si `ToList()` est appele trop tot:

```csharp
var query = movies.Include(m => m.Genre).ToList();
// Skip/Take/Where suivants portent sur IEnumerable, donc sont executes en mémoire.
```

Avec la requete IQueryable conservee jusqu'au `ToListAsync()` final, les filtres, tris et pagination sont traduits en SQL. Avec `ToList()` trop tot, toutes les lignes sont chargees puis traitees localement; les deux jeux ne retournent pas le meme SQL et la performance est moins bonne.

## Configuration de l'administrateur

Le mot de passe n'est jamais versionné. Lecture:

```powershell
dotnet user-secrets init
dotnet user-secrets set "AdminPassword" "MotDePasse-Admin-2026!"
dotnet user-secrets set "Admin:Email" "admin@tp4.local"
```

Une variable d'environnement peut aussi remplacer `AdminPassword`.

## Verification compilee

```powershell
dotnet build
dotnet ef migrations add AddIdentity --context AppIdentityDbContext --output-dir Migrations/Identity
dotnet ef database update --context AppIdentityDbContext
dotnet run
```

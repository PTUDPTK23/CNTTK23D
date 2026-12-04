# EduSubmit GraphQL (.NET 8)

This project applies the GraphQL teaching example to the EduSubmit assignment
list. REST and GraphQL are both available: REST returns every assignment field,
while GraphQL lets each screen select only the fields it needs.

## Design

1. **Fields for each screen:** the student list needs `id`, `title`, and
   `isOpen`; the instructor dashboard needs `id`, `title`, `dueDate`, and
   `submissionCount`.
2. **Types and relationship:** an `Assignment` has `id`, `title`,
   `description`, `dueDate`, `isOpen`, and a list of `Submission` records.
   The submission count is calculated from that list.
3. **Entry point:** `Query.assignments` takes no arguments and is served by
   `POST /graphql`. REST remains available at `GET /api/assignments`.
4. **Resolvers:** ordinary fields come from the assignment record;
   `dueDate` is formatted as `yyyy-MM-dd`; `submissionCount` counts the
   submission list.
5. **Errors:** an empty query, unsupported query shape, or unsupported field
   returns HTTP 400 with an `errors` array. A valid query returns HTTP 200
   with `data`.

The teaching schema is:

```graphql
type Assignment {
  id: Int!
  title: String!
  description: String!
  dueDate: String!
  isOpen: Boolean!
  submissionCount: Int!
}

type Query {
  assignments: [Assignment!]!
}
```

The deliberately small Regex executor supports flat field selections only; it
does not implement the complete GraphQL language.

The handout shows a `.slnx` solution, but this submission targets the requested
.NET 8 SDK, so it uses the compatible `.sln` format.

## Eight implementation steps

1. Create `GraphqlSubmissionSystem`, the API and console-client projects, and
   build the .NET 8 solution.
2. Add the `Assignment` and `Submission` records and three in-memory examples.
3. Create one `SimpleGraphqlExecutor` for the data, then map `/` and
   `POST /graphql`; keep `GET /api/assignments` as the REST comparison.
4. Implement `Execute` validation in `SimpleGraphqlExecutor.cs`: empty query,
   invalid shape, unsupported field.
5. Implement field shaping, including the computed `submissionCount`.
6. Send two valid screen queries and one invalid-field query from the client;
   display the `data` or `errors` result.
7. Measure the UTF-8 response-body byte counts for REST and the compact
   GraphQL list query.
8. Run the eight break tests in `requests.http` and record predictions and
   actual results below.

## Build and run

From this directory:

```powershell
dotnet build .\GraphqlSubmissionSystem.sln
```

Terminal 1 - API:

```powershell
dotnet run --project .\src\Submission.GraphqlApi\Submission.GraphqlApi.csproj --urls http://localhost:5000
```

Terminal 2 - client:

```powershell
dotnet run --project .\src\Submission.GraphqlClient\Submission.GraphqlClient.csproj -- http://localhost:5000
```

The client sends exactly three GraphQL POST requests: the student list, the
instructor dashboard, and one invalid-field query. It then fetches the REST
list once and compares the response-body sizes with the first GraphQL result.
The byte count is measured from the received UTF-8 bytes, not from formatted
console output.

## Live result

Build result: **Build succeeded, 0 warnings, 0 errors**.

The client returned HTTP 200 for both valid queries. The student list contained
only `id`, `title`, and `isOpen`; the dashboard returned `submissionCount`
values `2`, `1`, and `0`. The invalid `score` field returned:

```text
HTTP 400: Truong khong ho tro: score.
```

Measured response bodies for the included sample data:

| Request | Bytes |
|---|---:|
| REST `GET /api/assignments` (all fields and submissions) | 580 |
| GraphQL `POST /graphql` (`id title isOpen`) | 175 |
| GraphQL reduction for the list response | 69.8% |

The PDF's example reports 596 and 207 bytes; the exact size depends on the
sample strings and JSON response shape. These values above were measured from
the running .NET 8 API and client.

## Eight break tests

Each result below was sent to the running API at `http://localhost:5000`.

| # | Operation / prediction | Actual result | Explanation |
|---:|---|---|---|
| 1 | Request `Title`; predict HTTP 400 | HTTP 400, `Truong khong ho tro: Title.` | Field names are case-sensitive. |
| 2 | Request nested `submissions { status }`; predict HTTP 400 | HTTP 400, invalid-query-shape error | Nested selections are not supported. |
| 3 | Request `assignment(id: 1)`; predict HTTP 400 | HTTP 400, invalid-query-shape error | Arguments and singular `assignment` are not supported. |
| 4 | Request `id id title`; predict HTTP 200 with one `id` key | HTTP 200; response has `id` once | `Distinct` removes duplicate requested fields. |
| 5 | Request `banana { id } assignments { id }`; predict HTTP 200 | HTTP 200; returns assignment `id` values | The Regex parser finds `assignments` and ignores the unknown root field. |
| 6 | POST JSON without `Content-Type`; predict HTTP 415 | HTTP 415 Unsupported Media Type | JSON body binding requires the JSON content type. |
| 7 | GET `/graphql?query=...`; predict HTTP 405 | HTTP 405 Method Not Allowed | Only POST is mapped to `/graphql`. |
| 8 | Send `{"q":"..."}` instead of `{"query":"..."}`; predict HTTP 400 | HTTP 400, `Truy van GraphQL khong duoc rong.` | The request's `Query` property is null when the JSON key is wrong. |

The request bodies for these cases, along with the REST and two valid GraphQL
requests, are in [requests.http](./requests.http).

## Run-result screenshots

These screenshots were rendered from the actual .NET 8 build, HTTP responses,
client output, and eight live break-test results.

1. Build: ![Step 1 - build succeeded](./evidence/step-01-build.png)
2. Sample assignments: ![Step 2 - REST assignment data](./evidence/step-02-data.png)
3. API endpoints: ![Step 3 - endpoint response](./evidence/step-03-endpoint.png)
4. Field validation: ![Step 4 - unsupported field error](./evidence/step-04-validation.png)
5. Computed resolver: ![Step 5 - submission counts](./evidence/step-05-resolver.png)
6. Console client: ![Step 6 - three GraphQL queries](./evidence/step-06-client.png)
7. Byte comparison: ![Step 7 - REST and GraphQL response sizes](./evidence/step-07-bytes.png)
8. Break tests: ![Step 8 - all eight cases passed](./evidence/step-08-break-tests.png)

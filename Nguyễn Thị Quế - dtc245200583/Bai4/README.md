# BookGraphql (.NET 8)

This is the small, in-memory GraphQL teaching example from Part 2. It uses
Regex rather than a GraphQL package and intentionally does not support nested
selections, arguments, or aliases.

## The eight steps

1. Create the solution and the API/client projects; build with .NET 8.
2. Define the `Book` record, SDL fields, and five in-memory books.
3. Add `GET /` service information and the single `POST /graphql` endpoint.
4. Implement `ParseBookFields` with Regex to extract the requested fields.
5. Implement the four `ExecuteQuery` checks: empty query, invalid shape,
   unsupported field, then execution.
6. Implement `ShapeBook` so each result contains only requested fields.
7. Return `GraphqlResponse` with `data` or `errors`; ignore the helper
   `HasErrors` property in JSON.
8. Send compact, full, and invalid queries from the console client using
   `HttpClient`, `PostAsJsonAsync`, and `JsonElement`.

The SDL contract used in step 2 is:

```graphql
type Book {
  id: ID!
  title: String!
  author: String!
  year: Int
  genre: String
}

type Query {
  books: [Book!]!
}
```

The PDF asks for an `.slnx` solution, but .NET 8 cannot build that solution
format. This workspace uses the compatible `.sln` format instead.

## Run

From this directory, start the API in terminal 1:

```powershell
dotnet run --project .\BookGraphql.Api\BookGraphql.Api.csproj --urls http://localhost:5200
```

In terminal 2, run the client:

```powershell
dotnet run --project .\BookGraphql.Client\BookGraphql.Client.csproj -- http://localhost:5200
```

Open [requests.http](./requests.http) in VS Code and run each request to try
the API directly.

## Test matrix

| Test | Expected | Actual |
|---|---|---|
| `GET /` | 200 with service and GraphQL endpoint | PASS: 200 |
| Compact `id`, `title` selection | 200; only two fields per book | PASS: 200; 5 books |
| Full field selection | 200; all five fields per book | PASS: 200; 5 books |
| Unsupported `price` field | 400 with `errors` | PASS: 400 |
| Empty query | 400 with `errors` | PASS: 400 |
| Invalid query shape | 400 with `errors` | PASS: 400 |
| Wrong-case `Title` field | 400 with `errors` | PASS: 400 |
| `GET /graphql` | 405 Method Not Allowed | PASS: 405 |

## Break-test table

| Thao tác | Dự đoán | Kết quả thật | Giải thích |
|---|---|---|---|
| `{ books { Title } }` | 400 | 400, `Truong khong ho tro: Title` | Tên trường phân biệt hoa thường |
| `{ book(id: 3) { title } }` | 400 | 400, `Truy van can co dang...` | Bản Regex không hỗ trợ argument |
| `query: ""` | 400 | 400, `Truy van GraphQL khong duoc rong.` | Query rỗng bị chặn ở nấc 1 |
| `GET /graphql` | 405 | 405 Method Not Allowed | Chỉ ánh xạ POST |
| `Content-Type: text/plain` | 415 | 415 Unsupported Media Type | Endpoint cần JSON model binding |

## Run-result screenshots

The images below show the captured output from the corresponding build/API/client
checks. The client image contains the three required query results.

1. Build: ![Bước 1 - build thành công](./evidence/step-01-build.png)
2. Schema and sample data: ![Bước 2 - dữ liệu sách](./evidence/step-02-schema-data.png)
3. API service endpoint: ![Bước 3 - GET root](./evidence/step-03-endpoint.png)
4. Regex field parsing: ![Bước 4 - truy vấn rút gọn](./evidence/step-04-regex.png)
5. Query validation: ![Bước 5 - trường không hỗ trợ](./evidence/step-05-validation.png)
6. Resolver field shaping: ![Bước 6 - chỉ trả trường được yêu cầu](./evidence/step-06-shaping.png)
7. GraphQL error response: ![Bước 7 - lỗi truy vấn](./evidence/step-07-response.png)
8. Console client: ![Bước 8 - ba truy vấn](./evidence/step-08-client.png)

## EduSubmit GraphQL

The separate EduSubmit implementation required for Part 3 is in
[EduSubmit/GraphqlSubmissionSystem](./EduSubmit/GraphqlSubmissionSystem/README.md).

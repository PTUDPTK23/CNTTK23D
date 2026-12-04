// Lược đồ (SDL) – hợp đồng giữa máy chủ và máy khách:
//
//   type Book {
//     id: ID!
//     title: String!
//     author: String!
//     year: Int
//     genre: String
//   }
//
//   type Query {
//     books: [Book!]!
//   }
//
// Tên trường trong truy vấn viết camelCase (title), thuộc tính C# viết PascalCase (Title).

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Dữ liệu mẫu trong bộ nhớ (thay cho CSDL)
var books = new List<Book>
{
    new(1, "C# in Depth", "Jon Skeet", 2019, "Programming"),
    new(2, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Architecture"),
    new(3, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(4, "Learning GraphQL", "Eve Porcello", 2018, "Web"),
    new(5, "Distributed Systems", "Maarten van Steen", 2017, "Architecture")
};

app.MapGet("/", () => $"BookGraphqlApi – {books.Count} cuon sach trong bo nho");

app.Run();

// Kiểu dữ liệu C# – cài đặt của type Book trong lược đồ
record Book(int Id, string Title, string Author, int Year, string Genre);

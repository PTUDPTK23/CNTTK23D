# Kết quả chạy thực tế

Ngày kiểm thử: 04/12/2026.

## Build

```text
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

## Client HttpClient

Máy chủ chạy tại `http://localhost:5000/graphql`. Client đã gửi lần lượt ba truy vấn:

| Truy vấn | Dữ liệu chính nhận được |
| --- | --- |
| A | 5 phần tử `books`, mỗi phần tử chỉ có `id`, `title` |
| B | `C# in Depth`, `Jon Skeet`, năm 2019 |
| C | 2 sách thể loại GraphQL và `bookCount: 5` |

Client kết thúc với thông báo:

```text
Đã chạy thành công 3 truy vấn và nhận 3 kết quả khác nhau.
```

## Phá thử

Các phản hồi rút gọn đã quan sát:

```json
{"errors":[{"message":"The field `isbn` does not exist on the type `Book`."}]}
{"data":{"bookById":null}}
{"errors":[{"message":"The specified argument value does not match the argument type."}]}
{"data":{"books":[{"title":"Designing Data-Intensive Applications"},{"title":"Learning GraphQL"},{"title":"C# in Depth"},{"title":"GraphQL in Action"},{"title":"Distributed Systems"}]}}
```

Khi tắt server, client trả exit code 1 và in thông báo `Không gọi được máy chủ GraphQL`.


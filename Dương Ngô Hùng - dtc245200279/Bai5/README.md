# Bài 5 – Lời gọi nội bộ bằng gRPC

Sinh viên: **Dương Ngô Hùng** – MSSV **dtc245200279** – lớp CNTT K23D.

| Thư mục | Nội dung | Cổng | README |
|---|---|---|---|
| [CalcGrpc/](CalcGrpc/) | Phần 2: dịch vụ máy tính gRPC (8 bước), 4 phép unary, server streaming, lỗi, deadline, hủy, phá thử | 5200 | [CalcGrpc/README.md](CalcGrpc/README.md) |
| [EduSubmit/](EduSubmit/) | Phần 3: REST `POST /api/submissions` gọi dịch vụ chấm bằng gRPC, BT1 `GetSubmissionHistory`, so JSON/Protobuf | 5000, 5101 | [EduSubmit/README.md](EduSubmit/README.md) |

## Đối chiếu thang điểm

| Tiêu chí | Minh chứng |
|---|---|
| Chạy được | CalcGrpc: 4 phép + streaming. EduSubmit: `POST :5000` trả điểm do gRPC chấm; console gọi `:5101` trực tiếp; BT1. |
| requests.http | [EduSubmit/requests.http](EduSubmit/requests.http): 8 ca REST ở cổng 5000. |
| Giải thích | 5 câu hỏi thiết kế, `GrpcServices` Server/Client, bảng JSON/Protobuf, API ngoài và trong. |
| Phá thử | Mỗi phần một bảng: thao tác, dự đoán, kết quả thật, giải thích. |
| Git & PR | Thư mục `Bai5/`, commit theo bước, không có `bin/`, `obj/`. |

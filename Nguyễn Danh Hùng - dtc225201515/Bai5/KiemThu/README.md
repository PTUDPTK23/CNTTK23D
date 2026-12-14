# Kịch bản kiểm thử

1. Chạy server ở cổng 5000.
2. Chạy client với `SV001`, kiểm tra `GradeSubmission`, `GetSubmissionHistory`, `WatchSubmissions` và dòng đo 100 lần.
3. Gửi từng request trong `requests.http`, đối chiếu 200, 400, 404.
4. Dừng server, chạy lại client và ghi nhận lỗi `UNAVAILABLE`.

Kết quả phụ thuộc máy và độ trễ mạng. Không commit output sinh ra từ `bin/` hoặc `obj/`.

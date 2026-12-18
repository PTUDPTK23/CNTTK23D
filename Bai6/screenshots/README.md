# Ảnh theo từng mốc

Các ảnh PNG bên dưới chỉ hiển thị code và số dòng, kết xuất trực tiếp từ mã nguồn. Chúng **không phải ảnh chụp IDE hoặc ảnh chạy thật**. Công cụ chụp giao diện máy tính không kết nối được trong phiên này, và hai solution chưa chạy được vì Docker chưa cài, NuGet không truy cập được.

| Mốc | Ảnh |
|---|---|
| 1. RabbitMQ / Docker | [moc-01.png](source-previews/moc-01.png) |
| 2. Solution TaskQueueDemo | [moc-02.png](source-previews/moc-02.png) |
| 3. Contract TaskMessage | [moc-03.png](source-previews/moc-03.png) |
| 4. Gửi 5 message | [moc-04.png](source-previews/moc-04.png) |
| 5. Cấu hình Worker | [moc-05.png](source-previews/moc-05.png) |
| 6. ACK / NACK | [moc-06.png](source-previews/moc-06.png) |
| 7. appsettings Worker | [moc-07.png](source-previews/moc-07.png) |
| 8. Solution EduSubmit | [moc-08.png](source-previews/moc-08.png) |
| 9. Contract EduSubmit | [moc-09.png](source-previews/moc-09.png) |
| 10. API trả 202 | [moc-10.png](source-previews/moc-10.png) |
| 11. RabbitMQ publisher | [moc-11.png](source-previews/moc-11.png) |
| 12. Worker chấm bài | [moc-12.png](source-previews/moc-12.png) |
| 13. Requests HTTP | [moc-13.png](source-previews/moc-13.png) |

Có thể dựng lại ảnh bằng `powershell.exe -NoProfile -ExecutionPolicy Bypass -File screenshots/render-source-previews.ps1` từ thư mục workspace.

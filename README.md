# Game đoán số - Lab 06

Ứng dụng C# WinForms theo mô hình Server - Clients cho bài “Game đoán số”.

## Chức năng chính

- Server chọn số bí mật theo từng lượt và thông báo phạm vi cần đoán cho client.
- Nhiều client có thể kết nối TCP vào cùng server.
- Client nhập tên người chơi, nhập số dự đoán và xem thông báo từ server.
- Server hiển thị số cần tìm, phạm vi, lịch sử, số người tham gia và số lượt chơi.
- Client bị giới hạn tối thiểu 3 giây giữa 2 lần gửi dự đoán, có hiển thị đếm ngược.
- Client có chế độ tự động chơi, tự sinh số ngẫu nhiên chưa thử trong phạm vi hợp lệ.
- Sau lượt cuối, server thông báo người thắng chung cuộc theo tiêu chí:
  - nhiều lượt đoán đúng nhất;
  - nếu hòa, ít lượt đoán sai nhất;
  - nếu vẫn hòa, điểm cao hơn.
- Khi kết thúc, client lưu lịch sử server vào `history.txt` trong thư mục chạy chương trình.
- Server có xử lý gửi lịch sử lên `https://ctxt.io/new` theo dạng best-effort và ghi kết quả vào lịch sử.
- Server thông báo người thắng chung cuộc theo tiêu chí: số lượt đúng nhiều nhất, nếu hòa thì số lần sai ít nhất, nếu vẫn hòa thì điểm cao hơn.
- Server tính điểm cho từng người chơi: đoán đúng cộng 10 điểm, đoán sai hoặc ngoài phạm vi trừ 1 điểm.

## Cách chạy

Yêu cầu: .NET 9 SDK hoặc runtime có Windows Desktop.

Build toàn bộ solution:

```powershell
dotnet build NumberGuessingGame.sln
```

Chạy server:

```powershell
dotnet run --project GuessServer
```

Chạy một hoặc nhiều client ở các cửa sổ PowerShell khác:

```powershell
dotnet run --project GuessClient
```

Mặc định server dùng port `5000`, client kết nối tới `127.0.0.1:5000`.

## Cấu trúc

- `GuessServer`: giao diện và logic server TCP.
- `GuessClient`: giao diện và logic client TCP.
- `NumberGuessingGame.sln`: solution chứa hai project.

# BÁO CÁO LAB 06 - GAME ĐOÁN SỐ

# I. NỘI DUNG THỰC HIỆN

## 1. Thông tin sinh viên

- Họ và tên: ................................................
- MSSV: .....................................................
- Lớp: ......................................................
- Môn học: Lập trình mạng căn bản
- Bài thực hành: Lab 06 - Bài tập tổng hợp
- Đề tài chọn thực hiện: Game đoán số

## 2. Mục tiêu bài lab

Bài lab yêu cầu xây dựng một trò chơi đoán số đơn giản theo mô hình Server - Clients. Server sẽ sinh một số bí mật trong một khoảng ngẫu nhiên và thông báo phạm vi cần đoán cho các client. Nhiều người chơi có thể tham gia cùng lúc, gửi kết quả dự đoán về server. Người chơi đoán đúng nhanh nhất trong mỗi lượt sẽ thắng lượt đó, sau đó server bắt đầu lượt chơi mới.

Ứng dụng được xây dựng bằng C# WinForms, sử dụng TCP Socket để trao đổi dữ liệu giữa server và client.

## 3. Yêu cầu chức năng

Các yêu cầu chính của đề bài:

- Xây dựng ứng dụng theo mô hình Server - Clients.
- Client có giao diện nhập tên người chơi, nhập số dự đoán và xem thông báo từ server.
- Server có giao diện hiển thị số cần tìm, phạm vi số, lịch sử trò chơi, số người tham gia và số lượt chơi.
- Giới hạn thời gian giữa hai lần gửi kết quả dự đoán của client tối thiểu 3 giây.
- Client có tính năng tự động chơi, tự sinh số ngẫu nhiên trong phạm vi cần tìm và không trùng số đã thử.
- Server tự quyết định số lượt chơi, tối thiểu 5 lượt.
- Khi trò chơi kết thúc, client lưu lịch sử thông báo của server vào file `history_{tên_người_chơi}.txt`.
- Server gửi toàn bộ lịch sử trò chơi lên website `https://dpaste.com`.

Các yêu cầu mở rộng đã thực hiện:

- Thông báo người thắng chung cuộc khi kết thúc trò chơi.
- Xếp hạng người chơi theo tiêu chí:
  - số lượt trả lời đúng nhiều nhất;
  - nếu hòa, tổng số lần đoán sai ít nhất;
  - nếu vẫn hòa, điểm số cao hơn.
- Tính điểm cho người chơi:
  - đoán đúng: cộng 10 điểm;
  - đoán sai hoặc ngoài phạm vi: trừ 1 điểm.

## 4. Công nghệ sử dụng

- Ngôn ngữ lập trình: C#
- Framework: .NET 9
- Giao diện: Windows Forms
- Giao tiếp mạng: TCP Socket
- Định dạng dữ liệu trao đổi: JSON theo từng dòng
- IDE khuyến nghị: Visual Studio hoặc Visual Studio Code

## 5. Mô hình hệ thống

Ứng dụng gồm hai project chính:

- `GuessServer`: chương trình server quản lý trò chơi.
- `GuessClient`: chương trình client cho người chơi.

Luồng hoạt động tổng quát:

1. Server khởi động, lắng nghe kết nối TCP tại port `5000`.
2. Client nhập IP server, port và tên người chơi để kết nối.
3. Server tạo lượt chơi mới, sinh số bí mật và phạm vi cần đoán.
4. Server gửi phạm vi hiện tại cho tất cả client.
5. Client gửi số dự đoán về server.
6. Server kiểm tra kết quả:
   - nếu sai, cập nhật số lần sai và điểm;
   - nếu đúng, ghi nhận người thắng lượt và bắt đầu lượt mới.
7. Sau lượt cuối, server tổng kết người thắng chung cuộc, gửi lịch sử cho client và upload lịch sử lên `ctxt.io`.
8. Client lưu lịch sử vào file `history.txt`.

## 6. Thiết kế giao diện

### 6.1. Giao diện server

Server hiển thị các thông tin:

- Port server.
- Số lượt chơi.
- Nút bắt đầu và dừng server.
- Trạng thái server.
- Số bí mật hiện tại.
- Phạm vi số cần đoán.
- Số người chơi đang tham gia.
- Lượt chơi hiện tại.
- Lịch sử trò chơi.

Giao diện server được thiết kế dạng dashboard để dễ quan sát khi demo.

### 6.2. Giao diện client

Client hiển thị các thông tin:

- Địa chỉ server.
- Port kết nối.
- Tên người chơi.
- Ô nhập số dự đoán.
- Nút kết nối/ngắt kết nối.
- Nút gửi kết quả.
- Checkbox bật/tắt tự động chơi.
- Thời gian chờ giữa hai lần gửi.
- Phạm vi số cần đoán.
- Lượt chơi hiện tại.
- Số người chơi đang tham gia.
- Thông báo từ server.

## 7. Thiết kế giao thức trao đổi dữ liệu

Dữ liệu giữa server và client được gửi dưới dạng JSON theo từng dòng. Mỗi dòng là một thông điệp hoàn chỉnh.

### 7.1. Client gửi lên server

Client gửi thông điệp gồm:

- `Type`: loại thông điệp, ví dụ `join` hoặc `guess`.
- `Name`: tên người chơi khi tham gia.
- `Guess`: số dự đoán khi gửi kết quả.

Ví dụ client tham gia:

```json
{
  "Type": "join",
  "Name": "Player001"
}
```

Ví dụ client gửi số dự đoán:

```json
{
  "Type": "guess",
  "Guess": 57
}
```

### 7.2. Server gửi về client

Server gửi thông điệp gồm:

- `Type`: loại thông điệp, ví dụ `state`, `winner`, `gameover`.
- `Text`: nội dung thông báo.
- `Min`, `Max`: phạm vi số cần đoán.
- `Round`, `MaxRounds`: lượt hiện tại và tổng số lượt.
- `Players`: số người chơi đang kết nối.
- `Winner`: người thắng lượt nếu có.
- `History`: toàn bộ lịch sử khi trò chơi kết thúc.

## 8. Các chức năng đã cài đặt

### 8.1. Kết nối nhiều client

Server sử dụng `TcpListener` để lắng nghe kết nối. Mỗi client sau khi kết nối sẽ được xử lý trong một task riêng. Danh sách client đang kết nối được lưu lại để server có thể broadcast thông báo đến tất cả người chơi.

### 8.2. Sinh số bí mật và phạm vi ngẫu nhiên

Mỗi lượt chơi, server tự sinh:

- cận dưới `a`;
- cận trên `b`;
- số bí mật `x` sao cho `a < x < b`.

Server chỉ gửi phạm vi cho client, không gửi số bí mật.

### 8.3. Xử lý dự đoán

Khi client gửi số dự đoán, server kiểm tra:

- nếu số nằm ngoài phạm vi, tính là sai;
- nếu số nhỏ hơn số bí mật, server thông báo nhỏ hơn;
- nếu số lớn hơn số bí mật, server thông báo lớn hơn;
- nếu số bằng số bí mật, người chơi đó thắng lượt.

Sau khi có người thắng lượt, các đáp án còn lại của lượt đó bị bỏ qua và server bắt đầu lượt mới.

### 8.4. Giới hạn thời gian gửi 3 giây

Client có bộ đếm ngược 3 giây sau mỗi lần gửi số dự đoán. Trong thời gian này, nút gửi bị vô hiệu hóa. Khi hết thời gian chờ, client mới được gửi tiếp.

### 8.5. Tự động chơi

Client có checkbox `Tự động chơi`. Khi bật chức năng này, client sẽ:

- lấy phạm vi hiện tại do server gửi;
- sinh ngẫu nhiên một số trong phạm vi hợp lệ;
- kiểm tra số đó chưa từng được thử trong lượt hiện tại;
- tự động gửi kết quả lên server.

Khi sang lượt mới, danh sách số đã thử được xóa để client có thể chơi lượt mới.

### 8.6. Tính điểm

Server tính điểm cho từng người chơi:

- đoán đúng: cộng 10 điểm;
- đoán sai: trừ 1 điểm;
- đoán ngoài phạm vi: trừ 1 điểm.

Sau mỗi lần đoán, server gửi thông báo kèm số lần đúng, số lần sai và điểm hiện tại của người chơi.

### 8.7. Quy chế tính điểm

Mỗi người chơi có ba thông số chính được server theo dõi trong suốt trò chơi:

- `Wins`: số lượt đoán đúng.
- `WrongGuesses`: tổng số lần đoán sai.
- `Score`: điểm hiện tại của người chơi.

Quy tắc cập nhật điểm:

| Trường hợp | Cập nhật số lần đúng | Cập nhật số lần sai | Cập nhật điểm |
|---|---:|---:|---:|
| Đoán đúng số bí mật | +1 | +0 | +10 |
| Đoán sai trong phạm vi hợp lệ | +0 | +1 | -1 |
| Đoán ngoài phạm vi server cho | +0 | +1 | -1 |

Ví dụ server thông báo phạm vi:

```text
30 < x < 94
```

Nếu số bí mật là `57`:

- Người chơi đoán `40`: kết quả sai vì `40 < 57`, bị trừ 1 điểm.
- Người chơi đoán `100`: kết quả ngoài phạm vi, bị trừ 1 điểm.
- Người chơi đoán `57`: kết quả đúng, được cộng 10 điểm và thắng lượt đó.

Ví dụ quá trình tính điểm của một người chơi:

| Lần đoán | Kết quả | Điểm thay đổi | Điểm sau lượt |
|---:|---|---:|---:|
| 1 | Sai | -1 | -1 |
| 2 | Sai | -1 | -2 |
| 3 | Đúng | +10 | 8 |

Như vậy, điểm số không chỉ phụ thuộc vào việc đoán đúng mà còn bị ảnh hưởng bởi số lần đoán sai. Cách tính này khuyến khích người chơi dự đoán cẩn thận thay vì gửi quá nhiều đáp án ngẫu nhiên.

### 8.8. Xác định người thắng chung cuộc

Khi trò chơi kết thúc, server sắp xếp người chơi theo tiêu chí:

1. Số lượt đoán đúng nhiều nhất.
2. Nếu bằng nhau, số lần đoán sai ít nhất.
3. Nếu vẫn bằng nhau, điểm số cao hơn.

Server gửi kết quả thắng chung cuộc và bảng xếp hạng cho tất cả client.

Ví dụ bảng điểm cuối game:

| Người chơi | Số lượt đúng | Số lần sai | Điểm |
|---|---:|---:|---:|
| An | 2 | 5 | 15 |
| Bình | 2 | 3 | 17 |
| Chi | 1 | 1 | 9 |

Trong ví dụ trên, An và Bình cùng có 2 lượt đúng. Server xét tiếp tiêu chí số lần sai ít hơn, nên Bình thắng chung cuộc vì Bình sai 3 lần còn An sai 5 lần.

### 8.9. Lưu lịch sử và upload lịch sử

Khi kết thúc trò chơi:

- Client lưu toàn bộ lịch sử server gửi vào file `history_{tên_người_chơi}.txt`.
- Server gửi toàn bộ lịch sử trò chơi lên `https://dpaste.com/api/v2/`.
- Nếu upload thất bại do mạng hoặc website không phản hồi, server ghi lỗi vào lịch sử.
- Server gửi kèm đường link URL lịch sử đã upload xuống cho tất cả Client trong tin nhắn thông báo gameover.
- Thay vì tự động đóng cửa sổ chương trình, Server và Client sẽ chỉ ngắt kết nối/dừng lắng nghe để người dùng có thời gian xem lại kết quả và đường link.

## 9. Cấu trúc source code

```text
Lab06
├── GuessServer
│   ├── Form1.cs
│   ├── Form1.Designer.cs
│   ├── Program.cs
│   └── GuessServer.csproj
├── GuessClient
│   ├── Form1.cs
│   ├── Form1.Designer.cs
│   ├── Program.cs
│   └── GuessClient.csproj
├── NumberGuessingGame.sln
├── README.md
└── BaoCao_Lab06_GameDoanSo.md
```

Các hàm quan trọng:

- Server:
  - `StartServerAsync()`: khởi động server và chấp nhận client.
  - `HandleClientAsync()`: xử lý từng client.
  - `StartNewRound()`: tạo lượt chơi mới.
  - `ProcessGuessAsync()`: xử lý kết quả dự đoán.
  - `EndGameAsync()`: kết thúc trò chơi.
  - `GetScoreboardText()`: tạo bảng xếp hạng.
  - `UploadHistoryAsync()`: gửi lịch sử lên website.
- Client:
  - `ConnectAsync()`: kết nối tới server.
  - `ListenAsync()`: nhận thông báo từ server.
  - `SendGuessAsync()`: gửi số dự đoán.
  - `TryAutoPlayAsync()`: tự động sinh và gửi số dự đoán.
  - `SaveHistory()`: lưu lịch sử vào file.

## 10. Hướng dẫn chạy chương trình

Yêu cầu môi trường:

- Windows
- .NET 9 SDK hoặc runtime có Windows Desktop

Build solution:

```powershell
dotnet build NumberGuessingGame.sln
```

Chạy server:

```powershell
dotnet run --project GuessServer
```

Chạy client:

```powershell
dotnet run --project GuessClient
```

Có thể mở nhiều cửa sổ client để nhiều người chơi cùng lúc.

Nếu chơi trên cùng một máy:

- Client nhập server là `127.0.0.1`.
- Port mặc định là `5000`.

Nếu chơi trong cùng mạng LAN:

- Máy server chạy chương trình server.
- Các máy client nhập địa chỉ IP LAN của máy server, ví dụ `192.168.1.10`.
- Nếu bị firewall chặn, mở port TCP `5000` trên máy server.

Lệnh mở firewall trên Windows:

```powershell
netsh advfirewall firewall add rule name="GuessServer 5000" dir=in action=allow protocol=TCP localport=5000
```

Nếu client ở xa khác mạng, nên sử dụng VPN LAN ảo như Radmin VPN, ZeroTier, Tailscale hoặc Hamachi.

## 11. Kịch bản kiểm thử

### 11.1. Kiểm thử kết nối

Thực hiện:

1. Chạy server.
2. Bấm nút bắt đầu.
3. Chạy một client.
4. Nhập tên người chơi và bấm kết nối.

Kết quả mong đợi:

- Server hiển thị số người chơi là 1.
- Client nhận được phạm vi số cần đoán.
- Lịch sử server ghi nhận client đã tham gia.

### 11.2. Kiểm thử nhiều client

Thực hiện:

1. Chạy server.
2. Mở nhiều cửa sổ client.
3. Mỗi client nhập tên khác nhau và kết nối.

Kết quả mong đợi:

- Server cập nhật đúng số người chơi.
- Mỗi client đều nhận được thông báo từ server.
- Khi một client đoán, các client khác đều thấy thông báo.

### 11.3. Kiểm thử đoán sai

Thực hiện:

1. Client nhập một số trong phạm vi nhưng không đúng số bí mật.
2. Bấm gửi.

Kết quả mong đợi:

- Server thông báo số dự đoán nhỏ hơn hoặc lớn hơn số cần tìm.
- Người chơi bị trừ 1 điểm.
- Client phải chờ 3 giây mới được gửi tiếp.

### 11.4. Kiểm thử đoán đúng

Thực hiện:

1. Client nhập đúng số bí mật.
2. Bấm gửi.

Kết quả mong đợi:

- Server thông báo người thắng lượt.
- Người chơi được cộng 10 điểm.
- Server chuyển sang lượt mới.
- Các dự đoán khác trong lượt cũ bị bỏ qua.

### 11.5. Kiểm thử tự động chơi

Thực hiện:

1. Client kết nối server.
2. Bật checkbox `Tự động chơi`.

Kết quả mong đợi:

- Client tự sinh số trong phạm vi hợp lệ.
- Client không gửi trùng số đã thử trong cùng lượt.
- Client vẫn tuân thủ thời gian chờ 3 giây.

### 11.6. Kiểm thử kết thúc trò chơi

Thực hiện:

1. Chơi đủ số lượt server quy định.
2. Đợi trò chơi kết thúc.

Kết quả mong đợi:

- Server thông báo người thắng chung cuộc.
- Server hiển thị bảng xếp hạng.
- Client lưu file `history_{tên_người_chơi}.txt`.
- Server upload lịch sử lên `dpaste.com` và gửi kèm đường link URL xuống cho tất cả Client.
- Server và client ngắt kết nối nhưng vẫn giữ nguyên giao diện để người dùng có thể xem lại kết quả.

## 12. Nhận xét và hạn chế

Ưu điểm:

- Chương trình đáp ứng các yêu cầu chính của đề bài.
- Hỗ trợ nhiều client cùng tham gia.
- Có giao diện server và client riêng.
- Có tính năng tự động chơi.
- Có tính điểm và xếp hạng chung cuộc.
- Có lưu lịch sử trò chơi.
- Giao diện được thiết kế bằng code (Programmatic UI) sử dụng các Layout Panel (TableLayoutPanel, FlowLayoutPanel) nên có khả năng tự động co giãn (responsive) và tương thích cực tốt với mọi kích thước cửa sổ, khắc phục được nhược điểm vỡ bố cục thường gặp khi kéo thả cố định tọa độ bằng Toolbox.

Hạn chế:

- Chương trình dùng TCP trực tiếp nên khi client ở xa khác mạng cần cấu hình mạng, port forwarding hoặc VPN.
- Tính năng upload phụ thuộc vào kết nối Internet và độ ổn định của API (hiện đang dùng `dpaste.com`).
- Giao diện được xây dựng hoàn toàn bằng code (Programmatic UI) nhằm mục đích tìm hiểu sâu cách hoạt động của các Control trong WinForms, tuy nhiên điều này làm cho việc tinh chỉnh bố cục (layout) mất nhiều thời gian hơn so với thao tác kéo thả thông thường trên Designer.

## 13. Khó khăn gặp phải và hướng giải quyết

Trong quá trình thực hiện bài lab, nhóm đã gặp một số khó khăn và đã tiến hành khắc phục như sau:

**1. Xung đột file lịch sử khi chạy nhiều client trên cùng một máy**
- **Khó khăn:** Ban đầu tên file được lưu cứng là `history.txt`. Khi mở nhiều client trên cùng một máy để test, các client sẽ ghi đè lên cùng một file, dẫn đến mất dữ liệu của các người chơi khác hoặc gây lỗi do xung đột quyền ghi file.
- **Khắc phục:** Sử dụng kỹ thuật chuỗi nội suy (string interpolation) để ghép tên người chơi vào tên file: `$"history_{playerName}.txt"`. Nhờ vậy, mỗi người chơi sẽ có một file lịch sử riêng biệt.

**2. Giải phóng tài nguyên file sau khi ghi**
- **Khó khăn:** Cần đảm bảo file lịch sử được đóng an toàn sau khi ghi để tránh lỗi file bị khóa (file in use).
- **Khắc phục:** Sử dụng hàm tiện ích `File.WriteAllText(path, content, Encoding.UTF8)` của C#. Hàm này tự động mở, ghi và đóng file an toàn, giúp quản lý tài nguyên gọn gàng mà không cần dùng khối `using` hay quản lý `StreamWriter` thủ công.

**3. Lỗi tải lịch sử trò chơi lên `ctxt.io`**
- **Khó khăn:** Quá trình tự động gọi HTTP POST lên `https://ctxt.io/new` bị trang web từ chối và trả về URL đánh dấu là spam (`?reason=spam`) do cơ chế chống spam/bot của trang web.
- **Khắc phục:** Chuyển đổi dịch vụ lưu trữ từ `ctxt.io` sang API của `dpaste.com` (`https://dpaste.com/api/v2/`). Dịch vụ này hỗ trợ tốt việc tự động đẩy plain text từ ứng dụng và trả về trực tiếp URL link thân thiện.

**4. Ứng dụng thoát quá nhanh khi kết thúc trò chơi**
- **Khó khăn:** Ở phiên bản đầu tiên, sau khi thông báo kết thúc trò chơi, cả Server và Client đều tự động gọi lệnh đóng cửa sổ (`BeginInvoke(Close)`). Việc này diễn ra quá nhanh khiến người chơi không kịp đọc bảng xếp hạng chung cuộc cũng như đường link URL lịch sử. Ngoài ra URL lịch sử ban đầu cũng chưa được gửi xuống client.
- **Khắc phục:**
  - Sửa đổi Server: Thêm nội dung đường link URL vào thông báo `gameover` gửi cho các client. Thay đổi lệnh `Close()` thành `StopServer()` để server chỉ ngừng hoạt động mạng thay vì tắt cửa sổ.
  - Sửa đổi Client: Loại bỏ lệnh `Close()` và thay bằng hàm `Disconnect()`. Sau khi ngắt kết nối, người dùng vẫn có thể xem lại toàn bộ thông báo kết quả và dễ dàng click/copy đường link URL.

## 14. Kết luận

Qua bài lab này, nhóm đã xây dựng được ứng dụng Game đoán số theo mô hình Server - Clients bằng C# WinForms và TCP Socket. Ứng dụng cho phép nhiều người chơi tham gia, gửi dự đoán theo thời gian thực, giới hạn thời gian gửi, tự động chơi, tính điểm, xếp hạng người thắng chung cuộc và lưu lịch sử khi kết thúc trò chơi.

Bài thực hành giúp củng cố kiến thức về lập trình mạng TCP, xử lý nhiều client, truyền dữ liệu dạng JSON, cập nhật giao diện WinForms và tổ chức logic trò chơi trong mô hình client-server.

# II. TÀI LIỆU THAM KHẢO

1. Tài liệu hướng dẫn môn học Lập trình mạng căn bản.
2. Microsoft Learn (C# & .NET Documentation): Tham khảo cú pháp C# nâng cao, `TcpClient`, `TcpListener`, và `System.Text.Json`.
3. Tài liệu API của dịch vụ upload dpaste (https://dpaste.com/api/v2/).
4. **Trợ lý trí tuệ nhân tạo (AI Assistant):** Quá trình thực hiện có sử dụng công cụ AI (như Gemini/ChatGPT/Copilot) để hỗ trợ phân tích nguyên nhân lỗi (đặc biệt là lỗi file bị khóa, lỗi phân giải API trả về) và gợi ý cấu trúc mã nguồn tối ưu (hàm `File.WriteAllText`, cách gọi HTTP POST cho tính năng upload). Tác giả đã kiểm tra, rà soát và điều chỉnh lại toàn bộ mã nguồn phù hợp với yêu cầu bài lab.

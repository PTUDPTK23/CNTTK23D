from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[1]
out = root / "anh"
out.mkdir(exist_ok=True)
font = ImageFont.truetype(r"C:\Windows\Fonts\consola.ttf", 16)
small = ImageFont.truetype(r"C:\Windows\Fonts\consola.ttf", 13)
items = [
    ("01-contracts", "PubSub contracts", "PubSubDemo/src/EventContracts/Contracts.cs", 1, 32),
    ("02-publisher", "Topic publisher", "PubSubDemo/src/EventPublisher/Program.cs", 1, 55),
    ("03-subscriber", "Subscriber and ACK", "PubSubDemo/src/EventSubscriber/Program.cs", 1, 58),
    ("04-edu-contracts", "EduSubmit contracts", "EventDrivenNotificationSystem/src/EduSubmit.Contracts/Contracts.cs", 1, 32),
    ("05-api", "Submission API", "EventDrivenNotificationSystem/src/Submission.Api/Program.cs", 1, 49),
    ("06-worker", "Grading and event publish", "EventDrivenNotificationSystem/src/Grading.Worker/Program.cs", 1, 55),
    ("07-notification", "Notification hub", "EventDrivenNotificationSystem/src/Notification.Api/Program.cs", 1, 36),
    ("07b-subscriber", "Notification subscriber", "EventDrivenNotificationSystem/src/Notification.Api/Program.cs", 37, 110),
    ("08-client", "SignalR client", "EventDrivenNotificationSystem/src/Submission.RealtimeClient/Program.cs", 1, 50),
    ("09-analytics", "Analytics worker", "EventDrivenNotificationSystem/src/Analytics.Worker/Program.cs", 1, 50),
    ("10-http", "HTTP scenarios", "EventDrivenNotificationSystem/requests.http", 1, 60),
]
for name, title, path, first, last in items:
    lines = (root / path).read_text(encoding="utf-8-sig").splitlines()
    selected = list(enumerate(lines[first-1:last], first))
    width = min(1900, max(1100, 75 + max((len(line) for _, line in selected), default=0) * 10))
    image = Image.new("RGB", (width, 76 + 23 * len(selected)), "#0d1117")
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, width, 54), fill="#161b22")
    draw.text((18, 8), title, font=font, fill="#79c0ff")
    draw.text((18, 30), path, font=small, fill="#c9d1d9")
    for row, (number, line) in enumerate(selected):
        y = 64 + row * 23
        draw.text((12, y), f"{number:>3}", font=small, fill="#6e7681")
        draw.text((56, y), line, font=font, fill="#e6edf3")
    image.save(out / ("code-" + name + ".png"), optimize=True)


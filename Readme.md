# Voicespin — מימוש סעיפים 4–5

המאגר כולל API לטיפול באירועי פניות ובדיקת אינטגרציה אוטומטית. המימוש מבוסס על התרחיש והדרישות שב־[`doc/task.pdf`](./doc/task.pdf).

## הפרויקטים

### `Voicespin.Api`

Minimal API ב־ASP.NET Core, מכוון ל־.NET 10 (עומד בדרישת .NET 8 ומעלה), המשתמש ב־Entity Framework Core וב־SQL Server LocalDB.

- `POST /api/ticket-events` — בודק שדות חובה וערכים, שומר את האירוע ומעדכן או יוצר פנייה. אירוע `Created` פותח פנייה בסטטוס `Open`; אירוע `StatusChanged` מעדכן את הסטטוס ל־`InProgress` או `Resolved`.
- `GET /api/tickets/{ticketId}` — מחזיר את מזהה הפנייה, הלקוח, הנושא, הסטטוס וזמן העדכון האחרון.
- `TicketEvents` שומר את האירועים שהתקבלו, ו־`ProcessedEvents` שומר את מזהי האירועים שעובדו. `eventId` הוא מפתח ייחודי במסד הנתונים; שליחה חוזרת של אירוע שכבר עובד מחזירה הצלחה בלי להחיל את הנתונים שוב.
- העדכון ושמירת האירוע מתבצעים באותה טרנזקציה.

במימוש הזה אין RabbitMQ או Worker — סעיף 4 מציין שאין צורך לממש תור.

### `Voicespin.Api.Tests`

פרויקט xUnit לבדיקות API. בדיקת האינטגרציה מפעילה את ה־API באמצעות `WebApplicationFactory` ובסיס SQLite זמני בזיכרון, כך שהיא אינה משנה את מסד הנתונים המקומי `Voicespin`.

הבדיקה שולחת אירוע `Created`, אחריו אירוע `StatusChanged`, ואז שולחת שוב את אותו `eventId` עם סטטוס וזמן אחרים. היא מוודאת שהבקשה הכפולה מזוהה, שהסטטוס וזמן העדכון המקוריים נשמרים, ושלא נוספו רשומות אירוע/עיבוד כפולות.

## הכנת מסד הנתונים

מחרוזת החיבור מוגדרת ב־[`Voicespin.Api/appsettings.json`](./Voicespin.Api/appsettings.json) ומצביעה אל `(localdb)\MSSQLLocalDB`, מסד הנתונים `Voicespin`.

אם מסד הנתונים עדיין לא קיים, צרו אותו פעם אחת:

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -Q "IF DB_ID(N'Voicespin') IS NULL CREATE DATABASE [Voicespin];"
```

מתיקיית המאגר, צרו את הטבלאות והכניסו נתוני דוגמה:

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -d Voicespin -i 'doc\001-create-schema.sql' -b
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -d Voicespin -i 'doc\002-seed-sample-data.sql' -b
```

סקריפט יצירת הסכמה בטוח להרצה חוזרת, וכך גם סקריפט נתוני הדוגמה.

## הרצת ה־API

מתיקיית המאגר:

```powershell
dotnet run --project Voicespin.Api --launch-profile http
```

כתובת הבסיס היא `http://localhost:5050`.

דוגמה ליצירת פנייה:

```http
POST http://localhost:5050/api/ticket-events
Content-Type: application/json

{
  "eventId": "evt-1001",
  "ticketId": "T-501",
  "customerId": "C-100",
  "type": "Created",
  "status": "Open",
  "subject": "Customer cannot log in",
  "occurredAt": "2026-12-03T10:30:00Z"
}
```

שליחה ראשונה מחזירה `201 Created`; שליחה חוזרת של אותו `eventId` מחזירה `200 OK` עם `duplicate: true`. שדות `customerId` ו־`subject` הם אופציונליים. עבור `StatusChanged` יש לשלוח `status` עם הערך `InProgress` או `Resolved`.

קריאת פרטי פנייה:

```http
GET http://localhost:5050/api/tickets/T-501
```

אם הפנייה אינה קיימת, ה־API מחזיר `404 Not Found`. בקשה עם שדות חובה חסרים או ערכי אירוע לא תקינים מחזירה `400 Bad Request`.

## בדיקות — סעיף 5

להרצת הבדיקות מתיקיית המאגר:

```powershell
dotnet test Voicespin.Api.Tests\Voicespin.Api.Tests.csproj
```

נכללת לפחות בדיקה אוטומטית אחת ל־idempotency: שליחה חוזרת עם אותו `eventId` אינה משנה את הפנייה פעם נוספת ואינה יוצרת אירועים מעובדים כפולים. הבדיקה משתמשת במסד זמני בזיכרון ואינה זקוקה ל־LocalDB או לשירות RabbitMQ.


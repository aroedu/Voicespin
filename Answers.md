# Answers

## חלק א

ברגע שמתקבל אירוע, יתבצע validation לשדות חובה כמו `eventId`, `ticketId`, `type`, `occurredAt`.

אחר-כך יישמר האירוע בטבלת `incidents` בבסיס הנתונים.

על מנת למנוע כפילויות של אירוע, נגדיר אינדקס ל־`eventId` כ־`Unique Constraint`, ואז הוספת אירוע כפול תגרום להודעת שגיאה.

ברגע שהאירוע נשמר בבסיס הנתונים, מנסים לשלוח הודעה ל־RabbitMQ, ונשמרת הודעת לוג של אותה השליחה בטבלת `outbox`. אם RabbitMQ לא זמין והשליחה נכשלה, הדבר מתבטא בהודעה שנשמרת ב־`outbox`.

אחר כך תהליך `Publisher` נפרד עובר על טבלת `outbox`, קורא הודעות שנכשלו ולפי זה מנסה שוב לשלוח אותן ל־RabbitMQ ולפרסם אותן.

RabbitMQ מעביר את ההודעה ל־`Worker`. ה־`Worker` בודק האם `eventId` כבר עובד בעבר. אם לא, הוא יוצר פנייה במוסד הנתונים ושומר את ה־`eventId` בטבלת `ProcessedEvents`. באמצעות `ProcessedEvents`, ה־`Worker` מזהה שהאירוע כבר עובד ולא מבצע שוב את הפעולה.

אם ה־`Worker` הצליח, הוא שולח `ACK`. אם הוא לא הצליח, מתבצע `retry`. אם ההודעה נכשלת כמה פעמים, מעבירים אותה לתור `DLQ`, שמאפשר לבדוק אחר כך למה היא נכשלה.

נוסיף `Logging` מובנה עם `eventId`, `ticketId`, `Correlation ID`, סוג האירוע, זמני עיבוד ופרטי שגיאה, כדי לאפשר מעקב ואיתור תקלות מקצה לקצה.

## 2

```sql
SELECT TicketId, CustomerId, Subject, Status, UpdatedAt
FROM Tickets
WHERE CustomerId = :customerId
ORDER BY UpdatedAt DESC
FETCH FIRST 10 ROWS ONLY;
```

אינדקס מומלץ: `CustomerId`.

## 3

### בעיה 1

אם הקוד הזה רץ בשתי אפליקציות במקביל, יש סיכוי שיוכנסו שני אירועים זהים. אם קיים `Unique Constraint`, זה לא יקרה.

### בעיה 2

הקוד מנסה להוסיף אירוע ולפרסם אותו ב־RabbitMQ. אם RabbitMQ לא זמין, נוצרת בעיה.

צריך להוסיף מנגנון `Transactional Outbox` — לשמור את ההודעה בטבלת `outbox` ואחר כך לנסות לשלוח אותה שוב, באמצעות תהליך `Publisher` נפרד, כפי שמתואר בסעיף 1.

# Answers

## חלק א

ברגע שמתקבל אירוע, יתבצע validation לשדות חובה כמו `eventId`, `ticketId`, `type` ו־`occurredAt`.

אחר כך האירוע יישמר בטבלת `incidents` בבסיס הנתונים.

כדי למנוע כפילויות של אירועים, נגדיר אינדקס על `eventId` כ־`Unique Constraint`. לכן, ניסיון להוסיף אירוע כפול יגרום להודעת שגיאה.

ברגע שהאירוע נשמר בבסיס הנתונים, ייעשה ניסיון לשלוח הודעה ל־RabbitMQ, ובמקביל תישמר רשומת לוג של השליחה בטבלת `outbox`. אם RabbitMQ אינו זמין והשליחה נכשלת, ההודעה תישאר שמורה ב־`outbox`.

לאחר מכן, תהליך `Publisher` נפרד יעבור על טבלת `outbox`, יקרא את ההודעות שנכשלו וינסה לשלוח אותן מחדש ל־RabbitMQ.

RabbitMQ יעביר את ההודעה ל־`Worker`. ה־`Worker` יבדוק האם ה־`eventId` כבר עובד בעבר. אם לא, הוא ייצור פנייה במוסד הנתונים וישמור את ה־`eventId` בטבלת `ProcessedEvents`. באמצעות טבלת `ProcessedEvents`, ה־`Worker` יזהה שאירוע שכבר עובד בעבר אינו צריך להתבצע שוב.

אם ה־`Worker` הצליח, הוא ישלח `ACK`. אם הוא נכשל, יתבצע `retry`. אם ההודעה נכשלת כמה פעמים, היא תועבר לתור `DLQ`, שיאפשר לבדוק בהמשך מדוע היא נכשלה.

נוסיף `Logging` מובנה שיכלול `eventId`, `ticketId`, `Correlation ID`, סוג האירוע, זמני עיבוד ופרטי שגיאה, כדי לאפשר מעקב ואיתור תקלות מקצה לקצה.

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

אם הקוד הזה רץ בשתי אפליקציות במקביל, יש סיכוי שיוכנסו שני אירועים זהים. אם קיים `Unique Constraint` על `eventId`, הדבר לא יקרה.

### בעיה 2

הקוד מנסה להוסיף אירוע ולפרסם אותו ב־RabbitMQ. אם RabbitMQ אינו זמין, נוצרת בעיה.

יש להוסיף מנגנון `Transactional Outbox`: לשמור את ההודעה בטבלת `outbox`, ולאחר מכן לנסות לשלוח אותה מחדש במקרה של כשל, באמצעות תהליך `Publisher` נפרד, כפי שמתואר בסעיף 1.

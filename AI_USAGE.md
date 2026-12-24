<div dir="rtl">

2 בשלב תכנון המשימה AI כתב לי ככה:
באירוע פתיחה חובה לשלוח לקוח, נושא וסטטוס פתוח.
באירוע שינוי סטטוס הלקוח והנושא אינם חובה, ואם נשלחו הם לא דורסים את הקיים.
אז תיקנתי אותו שהדרישה היא :API אחד ticket-events שמטפל בכל הסטטוסים.

</div>

## Improvements before production

- Require HTTPS and authenticate the CRM that sends events.
- Strengthen protection against concurrent status updates to the same ticket (today: a concurrency token on `UpdatedAt`, up to 3 attempts).
- Add a foreign key from `Events` to `Tickets`.
- Replace `EnsureCreated` with EF Core migrations.

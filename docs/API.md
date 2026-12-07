# SMS panel services: API reference

Generated from the irnoti API reference. Every call is a thin wrapper over one HTTP endpoint (`https://api.irnoti.com/v1` + path). *Scope* is the API-key scope the call needs; *sandbox* means an `irn_test_…` key works.

## sms

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.Sms.SosAsync(new { … })` | `POST /sms/sos` | `sms.send` | — | ارسال تضمین‌شده (SOS) |
| `irnoti.Sms.SendAsync(new { … })` | `POST /sms/send` | `sms.send` | yes | ارسال پیامک |
| `irnoti.Sms.QuoteAsync(new { … })` | `POST /sms/quote` | `sms.read` | yes | برآورد هزینه |
| `irnoti.Sms.PatternAsync(new { … })` | `POST /sms/pattern` | `sms.send` | yes | ارسال پترن (قالب) |
| `irnoti.Sms.ListMessagesAsync(new { … })` | `GET /sms/messages` | `sms.read` | yes | فهرست پیام‌ها |
| `irnoti.Sms.GetMessageAsync("id")` | `GET /sms/messages/{id}` | `sms.read` | yes | جزئیات یک پیام |
| `irnoti.Sms.ListLinesAsync()` | `GET /sms/lines` | `sms.read` | — | خطوط من |
| `irnoti.Sms.ScheduledAsync()` | `GET /sms/scheduled` | `sms.read` | — | ارسال‌های زمان‌بندی‌شده و تدریجی |
| `irnoti.Sms.CancelBatchAsync("id")` | `POST /sms/batches/{id}/cancel` | `sms.send` | — | لغو دستهٔ زمان‌بندی‌شده |
| `irnoti.Sms.BatchPauseAsync("id")` | `POST /sms/batches/{id}/pause` | `sms.send` | — | توقف ارسال تدریجی |
| `irnoti.Sms.BatchResumeAsync("id")` | `POST /sms/batches/{id}/resume` | `sms.send` | — | ادامهٔ ارسال تدریجی |
| `irnoti.Sms.CheckAsync("id")` | `POST /sms/messages/{id}/check` | `sms.read` | — | استعلام فوری وضعیت تحویل |

## phonebook

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.Phonebook.ListGroupsAsync()` | `GET /phonebook/groups` | `phonebook.read` | — | گروه‌های دفترچه تلفن |
| `irnoti.Phonebook.CreateGroupAsync(new { … })` | `POST /phonebook/groups` | `phonebook.write` | — | ساخت گروه |
| `irnoti.Phonebook.AddContactsAsync("id", new { … })` | `POST /phonebook/groups/{id}/contacts` | `phonebook.write` | — | افزودن مخاطب |
| `irnoti.Phonebook.GetGroupAsync("id")` | `GET /phonebook/groups/{id}` | `phonebook.read` | — | جزئیات گروه |
| `irnoti.Phonebook.UpdateGroupAsync("id", new { … })` | `PATCH /phonebook/groups/{id}` | `phonebook.write` | — | ویرایش گروه |
| `irnoti.Phonebook.DeleteGroupAsync("id")` | `DELETE /phonebook/groups/{id}` | `phonebook.write` | — | حذف گروه |
| `irnoti.Phonebook.ListGroupContactsAsync("id", new { … })` | `GET /phonebook/groups/{id}/contacts` | `phonebook.read` | — | مخاطبین یک گروه |
| `irnoti.Phonebook.ImportContactsAsync("id", new { … })` | `POST /phonebook/groups/{id}/import` | `phonebook.write` | — | درون‌ریزی مخاطب از فایل |
| `irnoti.Phonebook.AddGroupMembersAsync("id", new { … })` | `POST /phonebook/groups/{id}/members` | `phonebook.write` | — | افزودن مخاطب موجود به گروه |
| `irnoti.Phonebook.RemoveGroupMemberAsync("id", "contactId")` | `DELETE /phonebook/groups/{id}/contacts/{contactId}` | `phonebook.write` | — | خروج یک مخاطب از گروه |
| `irnoti.Phonebook.RemoveGroupMembersAsync("id", new { … })` | `POST /phonebook/groups/{id}/members/remove` | `phonebook.write` | — | خروج چند مخاطب از گروه |
| `irnoti.Phonebook.ListContactsAsync(new { … })` | `GET /phonebook/contacts` | `phonebook.read` | — | همهٔ مخاطبان |
| `irnoti.Phonebook.CreateContactAsync(new { … })` | `POST /phonebook/contacts` | `phonebook.write` | — | ساخت مخاطب |
| `irnoti.Phonebook.DeleteContactsAsync(new { … })` | `POST /phonebook/contacts/delete` | `phonebook.write` | — | حذف گروهی مخاطبان |
| `irnoti.Phonebook.UpdateContactAsync("id", new { … })` | `PATCH /phonebook/contacts/{id}` | `phonebook.write` | — | ویرایش مخاطب |
| `irnoti.Phonebook.DeleteContactAsync("id")` | `DELETE /phonebook/contacts/{id}` | `phonebook.write` | — | حذف مخاطب |

## broker

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.Broker.ListAsync()` | `GET /broker/bots` | `broker.read` | — | فهرست سرویس‌ها |
| `irnoti.Broker.GetAsync("id")` | `GET /broker/bots/{id}` | `broker.read` | — | مشاهدهٔ یک ربات |
| `irnoti.Broker.CreateAsync(new { … })` | `POST /broker/bots` | `broker.write` | — | ثبت سرویس |
| `irnoti.Broker.RenameAsync("id", new { … })` | `PATCH /broker/bots/{id}` | `broker.write` | — | ویرایش نام |
| `irnoti.Broker.ReplaceTokenAsync("id", new { … })` | `PUT /broker/bots/{id}/token` | `broker.write` | — | تعویض توکن |
| `irnoti.Broker.RotateAsync("id")` | `POST /broker/bots/{id}/rotate` | `broker.write` | — | لینک جدید |
| `irnoti.Broker.DeleteAsync("id")` | `DELETE /broker/bots/{id}` | `broker.write` | — | حذف ربات |
| `irnoti.Broker.RequestAsync("id", new { … })` | `POST /broker/bots/{id}/request` | `broker.request` | — | ارسال درخواست به تلگرام |
| `irnoti.Broker.GetUpdatesAsync("id", new { … })` | `POST /broker/bots/{id}/updates` | `broker.request` | — | دریافت درخواست‌ها (Polling) |
| `irnoti.Broker.GetWebhookAsync("id")` | `GET /broker/bots/{id}/webhook` | `broker.read` | — | وضعیت وب‌هوک |
| `irnoti.Broker.SetWebhookAsync("id", new { … })` | `PUT /broker/bots/{id}/webhook` | `broker.write` | — | تنظیم آدرس بازگشتی (وب‌هوک) |
| `irnoti.Broker.DeleteWebhookAsync("id")` | `DELETE /broker/bots/{id}/webhook` | `broker.write` | — | حذف وب‌هوک |
| `irnoti.Broker.MoveAsync("id", new { … })` | `POST /broker/bots/{id}/move` | `broker.write` | — | انتقال ربات به پروژه |

## wallet

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.Wallet.GetAsync()` | `GET /wallet` | `wallet.read` | — | اعتبار |
| `irnoti.Wallet.TransactionsAsync(new { … })` | `GET /wallet/transactions` | `wallet.read` | — | تراکنش‌های کیف پول |

## verify

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.Verify.InfoAsync()` | `GET /verify/info` | `verify.read` | — | قیمت هر تأیید |
| `irnoti.Verify.CreateAsync(new { … })` | `POST /verify/sessions` | `verify.send` | yes | شروع نشست تأیید |
| `irnoti.Verify.ListAsync(new { … })` | `GET /verify/sessions` | `verify.read` | — | فهرست نشست‌های تأیید |
| `irnoti.Verify.GetAsync("id")` | `GET /verify/sessions/{id}` | `verify.read` | — | وضعیت یک نشست |
| `irnoti.Verify.CancelAsync("id")` | `POST /verify/sessions/{id}/cancel` | `verify.send` | — | لغو نشست |
| `irnoti.Verify.StatsAsync()` | `GET /verify/stats` | `verify.read` | — | آمار تأیید |
| `irnoti.Verify.PublicInfoAsync("token")` | `GET /verify/{token}` | — | — | اطلاعات صفحهٔ تأیید |
| `irnoti.Verify.PublicConfirmAsync("token", new { … })` | `POST /verify/{token}/confirm` | — | — | تأیید نشست با کاربر |
| `irnoti.Verify.PublicResendAsync("token")` | `POST /verify/{token}/resend` | — | — | ارسال دوبارهٔ کد |

## services

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.Services.AvailabilityAsync()` | `GET /services/availability` | `sms.read` | — | سرویس‌های فعال |
| `irnoti.Services.PricesAsync()` | `GET /services/prices` | `sms.read` | — | تعرفهٔ سرویس‌ها |
| `irnoti.Services.IntlRatesAsync()` | `GET /services/international/rates` | `sms.read` | — | نرخ پیامک بین‌المللی |
| `irnoti.Services.VoicefilesAsync()` | `GET /services/voicefile/files` | `sms.read` | — | پیام‌های صوتی آماده |
| `irnoti.Services.SmartAppsAsync()` | `GET /services/smart/apps` | `sms.read` | — | اپ‌های اعلان برای ارسال هوشمند |
| `irnoti.Services.RouteAsync("product")` | `GET /services/{product}/route` | `sms.read` | — | خط ارسال سرویس |
| `irnoti.Services.AudienceAsync("product")` | `GET /services/{product}/audience` | `sms.read` | — | تعداد مخاطب موجود |
| `irnoti.Services.QuoteAsync("product", new { … })` | `POST /services/{product}/quote` | `sms.read` | — | برآورد قیمت سفارش |
| `irnoti.Services.CreateAsync("product", new { … })` | `POST /services/{product}` | `sms.send` | — | ثبت سفارش سرویس |
| `irnoti.Services.ListAsync("product")` | `GET /services/{product}` | `sms.read` | — | سفارش‌های یک سرویس |
| `irnoti.Services.GetAsync("product", "id")` | `GET /services/{product}/{id}` | `sms.read` | — | جزئیات سفارش |
| `irnoti.Services.RefreshAsync("product", "id")` | `POST /services/{product}/{id}/refresh` | `sms.read` | — | به‌روزرسانی وضعیت سفارش |
| `irnoti.Services.CancelAsync("product", "id")` | `POST /services/{product}/{id}/cancel` | `sms.send` | — | لغو سفارش |

## voip

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.Voip.PriceAsync()` | `GET /voip/price` | `sms.read` | — | تعرفهٔ تماس |
| `irnoti.Voip.CallAsync(new { … })` | `POST /voip/calls` | `sms.send` | — | برقراری تماس (Click-to-Call) |
| `irnoti.Voip.CallsAsync(new { … })` | `GET /voip/calls` | `sms.read` | — | تاریخچهٔ تماس‌ها |
| `irnoti.Voip.OtpAsync()` | `POST /voip/otp` | `sms.send` | — | کد تأیید صوتی |
| `irnoti.Voip.LiveAsync()` | `GET /voip/live` | `sms.read` | — | تماس‌های زنده |

## linkTracker

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.LinkTracker.SendAsync(new { … })` | `POST /link-tracker/send` | `sms.send` | — | ارسال با لینک کوتاه ردیابی‌شده |
| `irnoti.LinkTracker.HoldoutsAsync()` | `GET /link-tracker/holdouts` | `sms.read` | — | آزمون‌های در انتظار تصمیم |
| `irnoti.LinkTracker.HoldoutNowAsync("id")` | `POST /link-tracker/holdouts/{id}/send-now` | `sms.send` | — | تعیین فوری برندهٔ آزمون |
| `irnoti.LinkTracker.CampaignsAsync()` | `GET /link-tracker/campaigns` | `sms.read` | — | کمپین‌های لینک‌دار |
| `irnoti.LinkTracker.CampaignAsync("batchId")` | `GET /link-tracker/campaigns/{batchId}` | `sms.read` | — | گزارش کمپین لینک‌دار |

## numberBanks

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.NumberBanks.ListAsync()` | `GET /number-banks` | `sms.read` | — | فهرست بانک‌های شماره |
| `irnoti.NumberBanks.FacetsAsync("id")` | `GET /number-banks/{id}/facets` | `sms.read` | — | فیلترهای بانک |
| `irnoti.NumberBanks.QuoteAsync(new { … })` | `POST /number-banks/quote` | `sms.read` | — | برآورد هزینهٔ ارسال از بانک |
| `irnoti.NumberBanks.SendAsync(new { … })` | `POST /number-banks/send` | `sms.send` | — | ارسال به شماره‌های بانک |

## projectSms

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.ProjectSms.SendAsync(new { … })` | `POST /project-sms/send` | `project.sms.send` | — | ارسال پیامک پروژه |
| `irnoti.ProjectSms.PatternAsync(new { … })` | `POST /project-sms/pattern` | `project.sms.send` | — | ارسال پترن پروژه |
| `irnoti.ProjectSms.QuoteAsync(new { … })` | `POST /project-sms/quote` | `project.sms.read` | — | برآورد هزینهٔ پیامک پروژه |
| `irnoti.ProjectSms.MessagesAsync(new { … })` | `GET /project-sms/messages` | `project.sms.read` | — | پیام‌های پروژه |
| `irnoti.ProjectSms.UsageAsync(new { … })` | `GET /project-sms/usage` | `project.sms.read` | — | مصرف بستهٔ پروژه |

## bots

| Call | HTTP | Scope | Sandbox | What it does |
|---|---|---|---|---|
| `irnoti.Bots.InfoAsync()` | `GET /botbuilder/info` | `bot.read` | — | اطلاعات ربات‌ساز |
| `irnoti.Bots.ListAsync(new { … })` | `GET /botbuilder/bots` | `bot.read` | — | فهرست ربات‌ها |
| `irnoti.Bots.GetAsync("id")` | `GET /botbuilder/bots/{id}` | `bot.read` | — | جزئیات ربات |
| `irnoti.Bots.CustomersAsync("id", new { … })` | `GET /botbuilder/bots/{id}/customers` | `bot.read` | — | مشتریان ربات |
| `irnoti.Bots.SubscribersAsync("id", new { … })` | `GET /botbuilder/bots/{id}/subscribers` | `bot.read` | — | مشترکین ربات |
| `irnoti.Bots.MessagesAsync("id", new { … })` | `GET /botbuilder/bots/{id}/messages` | `bot.read` | — | پیام‌های ارسالی ربات |
| `irnoti.Bots.StatsAsync("id")` | `GET /botbuilder/bots/{id}/stats` | `bot.read` | — | آمار ارسال ربات |
| `irnoti.Bots.ShopOrdersAsync("id", new { … })` | `GET /botbuilder/bots/{id}/shop/orders` | `bot.read` | — | سفارش‌های فروشگاه ربات |
| `irnoti.Bots.ShopStatsAsync("id")` | `GET /botbuilder/bots/{id}/shop/stats` | `bot.read` | — | آمار فروشگاه ربات |
| `irnoti.Bots.SendAsync("id", new { … })` | `POST /botbuilder/bots/{id}/send` | `bot.send` | — | ارسال پیام از ربات |
| `irnoti.Bots.OtpAsync("id", new { … })` | `POST /botbuilder/bots/{id}/otp` | `bot.send` | — | ارسال کد تأیید از ربات |

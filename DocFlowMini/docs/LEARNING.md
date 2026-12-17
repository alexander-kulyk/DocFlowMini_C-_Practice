<a id="route"></a>
# Як пройти один запит від початку до кінця

Відкрий папку DocFlowMini у Rider, Visual Studio або VS Code з підтримкою C#. Запускай проєкт у Debug без аргументів з інтерактивною консоллю. Для кожного уроку відкривай новий сеанс з початковим кодом. Вправи можна виконувати окремо. Після змін запускай `dotnet run -- --self-test`. Нижче стрілка між введеннями означає Enter після кожного значення.

У [Menu.RunAsync](../ConsoleUi/Menu.cs) команда 7 викликає `SendSingleAsync`. Введи ID 3, канал 1, натисни Enter без ліміту. [Input.Channel](../ConsoleUi/Input.cs) поверне `Ptah`. [DocumentService.SendAsync](../Application/DocumentService.cs) знаходить №3 через `Find` і вибирає відправника за ключем словника. [Document.PrepareSend](../Domain/Document.cs) через `RequireSendable` і `CanSend` перевіряє Signed та копіює дані у запит.

`await` у сервісі чекає на [PtahSender.SendAsync](../Delivery/Senders.cs). Після затримки провайдер кидає `DeliveryFailedException`. Сервіс додає подію через `RecordFailure`, виконує `throw;`. Таймер зупиняється у `finally`, а `RunAsync` показує причину. Повтори 7 → 3 → 2 → Enter. Тепер `MarkSent` збереже квитанцію і четверту подію.

```mermaid
sequenceDiagram
    participant M as Menu
    participant S as DocumentService
    participant D as Document
    participant P as IDocumentSender
    M->>S: SendAsync(3, channel, token)
    S->>D: PrepareSend()
    D-->>S: SendRequest
    S->>P: SendAsync(request, token)
    alt Ptah
        P-->>S: DeliveryFailedException
        S->>D: RecordFailure(channel, reason)
        S-->>M: DeliveryFailedException
    else Vchasno
        P-->>S: DeliveryReceipt
        S->>D: MarkSent(receipt)
        S-->>M: DeliveryReceipt
    end
```

Кожен урок займає близько 25 хвилин. Виділи 5 хв на читання, 7 на дебагер, 10 на вправу й 3 на самоперевірку. Вирази для експериментів вводь у Watch або вікні обчислення виразів на відповідній зупинці.

## 1. Консоль і синтаксис

**Мета** — простежити перетворення рядка на гроші. Команда 4 → Акт → Enter без партнера → 1200,50. Повтори з `1,200.50`.

1. [Menu.Create](../ConsoleUi/Menu.cs) читає поля й додає чернетку тільки після перевірок.
2. [Input.TryAmount](../ConsoleUi/Input.cs) отримує текст, повертає bool і заповнює `out decimal amount` без зміни реєстру. Невдача в Create веде до RuleException. RunAsync друкує причину й починає нову ітерацію.

**Що ти очікуєш побачити?** Зупинись на `amount = 0` у TryAmount, де `text` дорівнює `"1200,50"`. Друга точка на `service.Create` у меню покаже `amount == 1200.50m` тільки для першого вводу.

Перевір `text.ToCharArray()[4]`. Масив `char[]` має фіксовану довжину, елемент `','` має тип char. У JS індекс рядка дає рядок. У C# `var` виводить статичний тип з правої частини, тому `var price = amount` не дозволить потім присвоїти текст. У RunAsync `break` завершує switch, `continue` переходить до наступної ітерації while.

**Вправа · 10 хв.** Повторюй запит назви, якщо вона порожня. Пробіли не повинні переводити до контрагента, `/` має повертати до меню.
<details><summary>Підказка</summary>

Read уже обрізає пробіли. Обгорни лише читання назви в цикл.

</details>
<details><summary>Самоперевірка</summary>

1. Чому 1200,50 не залежить від системної локалі? Кома замінюється крапкою перед InvariantCulture.
2. Чому не можна судити про успіх за amount? Нуль є допустимою ціною, перевіряй bool.

</details>

## 2. Типи й модель

**Мета** — відрізнити відсутнє значення від нуля. Відкрий 3 → 5.

1. [Menu.Details](../ConsoleUi/Menu.cs) за ID отримує документ і друкує картку з історією.
2. [DocumentService.Find](../Application/DocumentService.cs) повертає посилання за ID або кидає виняток, даних не змінює.
3. [Display.PrintRow](../ConsoleUi/Display.cs) отримує Row і виводить текст із заміною для null.

**Що ти очікуєш побачити?** У Details на `var row` перевір `doc.PartnerId == null` і `doc.AmountUah == 0m`. У PrintRow для №5 вираз `r.Receipt?.Number ?? "—"` дає тире.

`int?` зберігає ознаку наявності значення. `string?` підказує компілятору, що посилання може бути null. Як і в TS, `!` приглушує попередження без перевірки під час виконання. На першій зупинці порівняй `ReferenceEquals(doc, service.Find(5))` з копією `int copy = doc.Id` у тимчасовому фрагменті. Зміна copy не зачіпає Id, обидва посилання бачать одну історію. decimal теж копіюється за значенням.

**Вправа · 7 хв.** Додай позначку ⚠ біля відсутнього партнера. У №5 збережи 0,00 грн, у №1 позначки не має бути.
<details><summary>Підказка</summary>

Зміни лише запасний текст після ?? для Partner.

</details>
<details><summary>Самоперевірка</summary>

1. Що повертає ?. без квитанції? null.
2. Чи можна передати 0 замість відсутнього партнера? Ні, такого ключа немає.

</details>

## 3. ООП та DI

**Мета** — замінити залежність через конструктор. Запусти 7 → 2 → 1 → Enter.

1. [Program.cs](../Program.cs) створює провайдери й передає їх разом із документами в конструктор.
2. [DocumentService](../Application/DocumentService.cs) будує словник і відхиляє повторний ключ. SendAsync бере ID, канал і токен, при успіху змінює документ і повертає квитанцію.
3. [PtahSender.SendAsync](../Delivery/Senders.cs) отримує копію реквізитів і токен, чекає й повертає квитанцію для №2. Доступу до стану документа немає.

**Що ти очікуєш побачити?** У конструкторі на TryAdd перший `sender.Channel` дорівнює Ptah. На `var request = doc.PrepareSend()` у сервісі `sender` має тип PtahSender і `doc.Id` дорівнює 2.

Це схоже на передачу клієнта API параметром у TS. У C# клас явно оголошує IDocumentSender. Обидва канали залежать від спільної перевірки документа. Підпис ставить Document.Sign, приватний сетер захищає Status від прямого присвоєння.

**Вправа · 12 хв.** Підстав реалізацію Ptah з фіксованою квитанцією TEST-42. Для №2 очікуй TEST-42 у картці без редагування сервісу.
<details><summary>Підказка</summary>

Реалізуй IDocumentSender, поверни Task.FromResult з DeliveryReceipt. У Program заміни один об’єкт. Після досліду віднови Ptah для демо.

</details>
<details><summary>Самоперевірка</summary>

1. Де задається затримка? У первинному конструкторі відправника.
2. Хто закриває документ після доставки? Сервіс викликає Document.MarkSent.

</details>

## 4. Колекції й LINQ

**Мета** — побачити, коли шість документів стають двома рядками. Введи 2 → 2 → Enter без партнера → РАХУНОК. Після перегляду натисни Enter і вибери 9.

1. [DocumentService.Report](../Application/DocumentService.cs) приймає фільтр і передає дані в Build без зміни документів.
2. [DocumentQueries.Build](../Application/DocumentQueries.cs) з умов формує запит, проєктує значення в Row, виконує ToList і повертає знімок із підсумками.
3. [Display.Browse](../ConsoleUi/Display.cs) читає команди та друкує сторінку. DocumentQueries.GetPage отримує список і номер, повертає Page<T> через Skip і Take без зміни джерела.

**Що ти очікуєш побачити?** У Build на `var rows` значення `filter.Status` дорівнює Signed, `query` ще відкладений (розгортання в дебагері може виконати запит). На `var groups` перевір `rows.Count == 2` і ID 2, 6. Сума у звіті становить 2650,75 грн.

Where і Select нагадують filter і map, але Array.filter виконується одразу. FirstOrDefault подібний до find. Порівняй `rows.FirstOrDefault(r => r.Id == 99)` (null) з `rows.Select(r => r.Id).FirstOrDefault(id => id == 99)` (0). `rows.Count` рахує елементи, Capacity показує місткість буфера. На відміну від масиву, List росте. У Report перевір `ReferenceEquals(documents[0], documents.ToList()[0])`. Новий список містить ті самі посилання, тому Build копіює поля в записи. У GetPage для семи рядків `7 / 3` дає 2, а `(7 + 2) / 3` дає 3. Цей самий метод приймає DocumentEvent.

**Вправа · 12 хв.** Додай включний поріг суми. У чистому сеансі при 800,25 мають лишитися 1, 2, 3, 4 на двох сторінках, без порога всі шість.
<details><summary>Підказка</summary>

Додай decimal? до Filter, умову Where та запит у Menu.SetFilter. Використай Input.TryAmount.

</details>
<details><summary>Самоперевірка</summary>

1. Чому обидва рахунки збережені? Запит не усуває дублікати за назвою.
2. Де рахуються підсумки? У Build до GetPage за всіма відібраними рядками.

</details>

## 5. Асинхронність

**Мета** — простежити скасування очікування. Спробуй 7 → 6 → 1 → 10. Зупинки можуть змінити момент скасування. Для спостереження успіху повтори без ліміту.

1. [Menu.SendSingleAsync](../ConsoleUi/Menu.cs) перетворює ліміт у CancelAfter, передає токен і виводить час навіть при скасуванні.
2. [DocumentService.SendAsync](../Application/DocumentService.cs) передає токен далі, чекає квитанцію і фіксує успіх одразу після її отримання.
3. [PtahSender.SendAsync](../Delivery/Senders.cs) очікує Task.Delay з токеном. Скасована задача передає виняток через await. Журнал не змінюється.

**Що ти очікуєш побачити?** На Task.Delay у PtahSender перевір `request.Id == 6` та `cancellationToken.CanBeCanceled == true`. На `doc.MarkSent(receipt)` у сервісі без ліміту побачиш `receipt.Number == "PT-0006"` і ще Signed.

Task<T> подібний до Promise<T>. Метод async починає виконуватись синхронно до першого незавершеного await. У C# задача має окремий стан скасування. Task.CompletedTask дає вже завершену задачу без результату для синхронних перевірок. У SendBatchAsync перелік Select запускає операції під час обходу в WhenAll. Очікування перекриваються, порядок результатів відповідає порядку задач. Це не вимагає паралельних обчислень.

**Вправа · 10 хв.** Порівняй на чистих запусках 8 → 2,6 → 1 і тимчасову послідовну версію. Обидві мають дати PT-0002 і PT-0006. Вимірюй лише виконання пакета без введення. Орієнтир — один інтервал затримки проти двох.
<details><summary>Підказка</summary>

Після розбору ids запусти Stopwatch. Для другого варіанта у foreach додавай результат await SendOneAsync до локального списку. Порівняй Elapsed.TotalMilliseconds без зупинок.

</details>
<details><summary>Самоперевірка</summary>

1. Що буде з №6 після скасування до квитанції? Signed без нової події.
2. Чому після успішної відповіді немає перевірки токена? Уже отриману квитанцію треба зберегти.

</details>

## 6. Винятки

**Мета** — локалізувати відмову одного елемента. Введи 8 → 2,3,1 → 1.

1. [PtahSender.SendAsync](../Delivery/Senders.cs) для запиту №3 кидає DeliveryFailedException після очікування.
2. [DocumentService.SendAsync](../Application/DocumentService.cs) перехоплює відмову на await, викликає RecordFailure й повторно кидає виняток. SendOneAsync перетворює його на SendResult із Failed лише для цього ID.
3. [Document.RecordFailure](../Domain/Document.cs) за каналом і причиною додає одну подію без зміни статусу. Пакет повертає Sent, Failed, Rejected у порядку вводу.

**Що ти очікуєш побачити?** На `doc.RecordFailure` перевір `doc.Id == 3` та `ex.Message == "Тестова відмова провайдера"`. На `throw;` у сервісі `doc.History.Count == 3`. Після завершення відкрий картку №2 і перевір PT-0002.

У JS часто застосовують один catch і instanceof. У C# спрацьовує перший сумісний catch, тому спеціальні типи ставлять перед загальним Exception. `throw;` зберігає початковий стек, `throw ex;` змінює точку його відліку. Для одиночної команди обробником є RunAsync. У пакеті SendOneAsync відрізняє скасування від відмови, тому очікувані винятки не зривають WhenAll.

**Вправа · 10 хв.** У сценарії 08 перед Vchasno додай ще одну спробу Ptah. Перевір дві DeliveryFailed, Signed і відсутність квитанції. Після успіху має бути п’ять подій.
<details><summary>Підказка</summary>

Повтори ThrowsAsync і зміни очікуваний рядок Events лише у цьому тесті. Запусти `dotnet run -- --self-test`.

</details>
<details><summary>Самоперевірка</summary>

1. Чому №1 не отримав DeliveryFailed? Його зупинило правило статусу до провайдера.
2. Що станеться з неочікуваним винятком? Він вийде з SendOneAsync і проявиться при await WhenAll.

</details>

## 7. Сучасний C#

**Мета** — розрізнити правило статусу та значення квитанції. Введи 7 → 2 → 2 → Enter, потім повтори той самий запит.

1. [Document.PrepareSend](../Domain/Document.cs) запитує RequireSendable і створює SendRequest без зміни документа.
2. [StatusExtensions.CanSend](../Domain/Types.cs) приймає DocumentStatus та повертає bool без побічних ефектів.
3. [DocumentService.SendAsync](../Application/DocumentService.cs) передає отриманий запис у MarkSent, що додає подію і зберігає квитанцію. Друга спроба завершується до провайдера.

**Що ти очікуєш побачити?** На `if (!Status.CanSend())` у RequireSendable спочатку `Status == DocumentStatus.Signed`. Перевірка спрацює також усередині MarkSent. На `Receipt = receipt` перевір `receipt.Number == "VC-0002"`. При повторному запиті статус уже Sent.

На другій зупинці перевір `receipt == (receipt with { })` і `ReferenceEquals(receipt, receipt with { })`. Отримаєш true і false. Для record діє рівність за значеннями, JS порівнює об’єкти через === за посиланням. `receipt with { Number = "TEST" }` створює копію зі зміненим полем. Оригінал не зміниться.

Мініексперимент для окремого фрагмента

```cs
internal class Preview
{
    protected string Label(Document doc) => doc.Title;
}
```

internal обмежує видимість типу збіркою. protected дозволяє виклик Label усередині Preview та похідних класів. Спроба `new Preview().Label(service.Find(2))` з Program не скомпілюється. У самому Document відкритий public getter і private setter дозволяють читати статус з меню, змінювати його може лише клас.

**Вправа · 10 хв.** Додай метод розширення для української назви статусу. У таблиці для №2 очікуй «Підписано», а в JSON після команди 10 залиш Signed.
<details><summary>Підказка</summary>

Додай у StatusExtensions метод з параметром this DocumentStatus і switch. Використай його лише в Display.PrintRow.

</details>
<details><summary>Самоперевірка</summary>

1. Чи додає розширення дані до enum? Ні, це статичний метод із зручним синтаксисом виклику.
2. Що робить with з вкладеними посиланнями? Копіює їх поверхнево, якщо явно не задати заміну.

</details>

## Тема → файл і метод → як перевірити

| Тема | Файл і метод | Як перевірити |
|---|---|---|
| C# Syntax | [Input.cs](../ConsoleUi/Input.cs) TryAmount | 4, сума 1200,50 |
| Type System, Nullable, Generics | [DocumentQueries.cs](../Application/DocumentQueries.cs) GetPage | Реєстр і історія №5, тести 05, 14 |
| OOP та Dependency Injection | [SelfTests.cs](../Scenarios/SelfTests.cs) SpySender.SendAsync | Тест 07 перевіряє токен |
| Collections & LINQ | [DocumentQueries.cs](../Application/DocumentQueries.cs) Build | Тест 12, два рахунки |
| Async Programming | [DocumentService.cs](../Application/DocumentService.cs) SendBatchAsync | Пакет 2,6 |
| Error Handling | [DocumentService.cs](../Application/DocumentService.cs) SendOneAsync | Пакет 2,3,1 |
| Records, Enums, Access Modifiers, Extension Methods | [Types.cs](../Domain/Types.cs) CanSend | Повторна доставка №2 |

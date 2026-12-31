# 00012 — The parts a theme writes in the dialogs

> Status: **approved 2026-12-31**. Supersedes nothing. Carries out the first of the two caveats left of
> [`00006`](00006-a-theme-switch-for-every-avalonia-app.md) (`PROGRESS.md`, Next), by the maintainer's choices of
> 2026-12-03, that a part a theme's template writes is held as fully as the package's own, in both families, and of
> 2026-12-30, that it comes next. Extends [`00007`](00007-dialogs-a-test-can-build.md)'s decision 4 and
> [`00008`](00008-dialog-strings-a-host-can-replace.md)'s keys.

A dialog with a long message shows a scroll bar, and a scroll bar is made of parts: the bar, a button at each end, the track on
each side of its thumb, and the thumb. The host's theme writes them, not the package. Semi and Fluent name the buttons and the
thumb themselves, in English, leave the bar with no name, and give none an automation id. So a translated app says "Line down"
in its dialogs, a screen reader meets a scroll bar with no name, and a harness cannot find any of it. No test sees this: the
walk over the dialogs reads each window before it is shown, when no such part exists.

## The requirement

| # | Requirement |
|---|---|
| a | Each interactive part that Semi's or Fluent's templates write in a window or a control of the package, shown or hidden, has a name, in the host's words, and an automation id unique in its window; and a tooltip, but for a scroll bar and its parts, which take none |
| b | The walks read those parts, and every other place a control may be that they miss today: a context menu, a flyout, a tooltip that is a control, and the controls inside a template's content. They read them for words as well as for names, tooltips and ids |
| c | A context menu a theme sets stays the theme's, as in ScopedEditors (`00010`, requirement h) |
| d | The buttons of a confirmation and of the unsaved-changes question are in the window however long the message is, and a person reads the whole message with the mouse or with the keyboard alone. A person can resize the three windows, and no scroll bar shows while the message fits. Those three and the two alerts open no higher than their screen has room for (the maintainer's choices of 2026-12-31) |

## What exists

Measured on 2026-12-30 and 2026-12-31 on the code of `622589d`, on the headless platform, Avalonia 12.1.3 with Semi 12.1.0 and with Fluent 12.1.3, over every
row of the tests' `DialogWindows` and `CommonControls`.

| Source | What it shows |
|---|---|
| Where parts are | Five windows hold something a theme writes parts in. `AlertDialog` and `MessageAlertDialog` hold a scroll viewer, `InputDialog` a text box, and `FatalErrorDialog` and `NonFatalNoticeDialog` a text box in a scroll viewer. `ConfirmDialog`, `MessageConfirmDialog`, `UnsavedChangesDialog` and `ThemeToggleButton` hold nothing of the kind |
| The parts | Twelve in each scroll viewer and in each text box: two bars, each with four `RepeatButton`s and a `Thumb`. Under Semi a text box also has a clear `Button` and a reveal `ToggleButton`. In all, 90 under Semi and 84 under Fluent |
| What a person meets | With a short text, none of them. With a long one, the bars of four windows: `AlertDialog`'s and `MessageAlertDialog`'s vertical one, and both of `FatalErrorDialog`'s and `NonFatalNoticeDialog`'s. Semi's clear and reveal buttons stay hidden, since a style class shows each and the dialogs set neither |
| Their names today | "Line up", "Page up", "Position", "Column left" and the rest, the themes' own, in English; none for the bars; `Avalonia.Media.StreamGeometry` for Semi's clear button and none for its reveal button. No part has an id or a tooltip |
| Styles built in C# | A prototype of decision 1 gave each of the parts, under both themes, its own name and an id no other part in its window has. The package's project built with no warning, the trim analyser's among them |
| A host's style for such a part | One in the application's styles, with a selector as specific, lost to the prototype's, which the control itself holds |
| The three questions | `ConfirmDialog`, `MessageConfirmDialog` and `UnsavedChangesDialog` have no scroll viewer, no greatest height, and cannot be resized. With a message of 80 lines the window stops at 1080 and its buttons end at 1281, 1325 and 1281, outside it. `AlertDialog`, which scrolls, stops at 720 with its button inside |
| Resizing them | Alone it is not enough: with 80 lines each still opens with its buttons outside, and they come into the window at a height of 1281 to 1325. Laid out as decision 7 has it, each opens 720 high with its buttons inside, and keeps them inside dragged to 300. With 5 lines each opens at the height it has today. Its bar, read at each length from 1 line to 60 under both themes, is off up to 42 lines (39 in `MessageConfirmDialog`), on from the next, and off again once the window is tall enough. None of the three has a least width, since none could be dragged: two buttons are cut below 260 and the unsaved-changes question's three below 400 |
| Their Tab order | In `MessageConfirmDialog` and `UnsavedChangesDialog` Tab reaches the message first, then the buttons. Laid out as `MessageAlertDialog` is, its docked button added before its message, Tab reached the buttons first, "Don't save" before any other. In a grid whose children keep the order they are read, it is as today |
| Scrolling with the keyboard | Page Down scrolls a view only from something in it that has the focus. In both alerts Tab reaches the message, a selectable text, and Page Down scrolls it. The messages of `MessageConfirmDialog` and `UnsavedChangesDialog` are selectable texts too. `ConfirmDialog`'s is a plain text block, which Tab passes over: in a scroll viewer beside a button, no key scrolled it |
| A small screen | A window 720 high does not fit a screen with less room than that, as one of 1080 pixels at 150%, whose 720 the taskbar and the window's own title bar share. Avalonia centres such a window on its owner and does not move it to fit (`Window.cs`, 1339-1370), so a long message can put the title bar and the buttons past the screen's edges, in the alerts today too. Read in the source, not seen on such a screen. `AvaloniaDialogService`, which shows the five, has each one's owner before it shows it, and Avalonia gives the owner's screen, that screen's working area and the owner's frame |
| Other long texts | 80 lines in `InputDialog`'s prompt, in the message above the details of `FatalErrorDialog` or `NonFatalNoticeDialog`, or in the title an error alert or a `MessageAlertDialog` or `MessageConfirmDialog` shows above its message, put the buttons outside the window as well. Under Semi each keeps them inside up to 29 lines in a notice, 35 in a fatal error, 43 in an alert's title, and 64 in a prompt or a confirmation's title |
| ScopedEditors | Names the same parts by styles in its markup, in the words of thirteen `WrapperStrings` keys, and its tests' `Walker` reaches every place requirement b names (`00010`, decisions 9 and 14) |

## Decisions

| # | Decision | Why |
|---|---|---|
| 1 | **An internal `DialogParts` gives a scroll viewer or a text box the styles for its parts, built in C# and held by that control.** Each style sets one part's name and id. Its selector starts at the control, by its automation id, and reaches the part through `/template/` | Styles held by the control reach nothing outside it, so the host's other windows keep what their theme gives them. A value a template sets gives way only to a style whose selector has an activator, which the match on the id is. In C#, the trim analyser reads it, and the package needs no markup |
| 2 | **An id is the control's, then the part's role**, in ScopedEditors' roles: `DialogDetails#vscroll`, `DialogDetails#vscroll#up`, `DialogInput#clear`. A dialog's scroll viewer, which has no id today, gets one, `DialogScroll` | Unique in a window by construction, and one scheme for a harness that drives both families |
| 3 | **Thirteen `DialogStrings` keys, with the names and the defaults `WrapperStrings` has for the same parts** (below), read when the window is built | A host that uses both packages translates each word once. Neither theme translates its own: both write them in their templates as English text, so no translation is lost. Read at the build, an open dialog keeps the words it was built with, as `00008` has it |
| 4 | **Semi's clear and reveal buttons are named though the dialogs never show them** | The maintainer's choice of 2026-12-03 names them. A host's style can show either, and the one would then be read as a type's name and the other as nothing |
| 5 | **A host changes these words through `DialogStrings`, and not through a style** | The package's styles are nearer the part, so they win. The key is how a host replaces every other word of a dialog's |
| 6 | **The walk reads each window shown, under Semi and under Fluent, with each part a theme hides made visible**, beside today's walk of the unshown window. It reaches every place requirement b names, and tells a control by who made it, never by what it lacks: a theme's has a templated parent, and the rest are the package's. A theme's context menu is counted and passed over. It is AppServices' own walker, modelled on ScopedEditors'. `AppServices.Tests` references `Avalonia.Themes.Fluent` for it | A part exists only once its window is shown and its control visible. The two themes write different parts. Told by what it lacks, a control that lost its name would be passed over. The families' tests share no code, so each family can be moved or dropped alone |
| 7 | **The three questions scroll their message and can be resized.** Each is a grid of the header, the message in a scroll viewer that takes the room left, and the buttons, in that order, which is the order Tab reaches them in. The vertical bar is `Auto`, so that it shows only while the message does not fit. However it is dragged, a window is no higher than 720, as the alerts are, no narrower than it opens, and no shorter than the least height it has today. `ConfirmDialog`'s message becomes a selectable text, as `AlertDialog`'s is, with that one's id and tooltip, `DialogText` and `TipSelectText`. A short message looks as it does today, and Tab stops at it in `ConfirmDialog` too | Requirement d. Today a long list of unsaved files leaves a person no button to click, and only the keyboard answers. A plain text that scrolled would turn that round: its end out of the keyboard's reach. The scroll viewers this adds bring parts that decisions 1 to 3 name |
| 8 | **A mathematical symbol counts as a symbol in a name**, as in ScopedEditors' walker | A screen reader reads one by its own name too |
| 9 | **The three questions and the two alerts open no higher than their screen has room for.** Before it shows one, the service sets its greatest height to the lesser of 720 and the height of the working area of its owner's screen, less a window's frame. Where the platform gives no screen, 720 stands | Requirement d. A button inside a window that reaches past the screen is no nearer to hand than one outside the window. With the height fitted, Avalonia's own placing keeps the whole window on the screen. The alerts have the same fault and the same cure |

### The keys

| Key | Default |
|---|---|
| `NameScrollHorizontal`, `NameScrollVertical` | Horizontal, Vertical |
| `NameScrollColumnLeft`, `NameScrollColumnRight` | Column left, Column right |
| `NameScrollPageLeft`, `NameScrollPageRight` | Page left, Page right |
| `NameScrollLineUp`, `NameScrollLineDown` | Line up, Line down |
| `NameScrollPageUp`, `NameScrollPageDown` | Page up, Page down |
| `NameScrollPosition` | Position |
| `TipClearText` | Clear the text |
| `TipRevealText` | Show or hide the text |

A key is permanent once released.

### Dismissed

- **Naming only the two bars**, which the themes leave unnamed: two keys in place of thirteen, but a translated app would go on
  saying "Line down", and the parts would have no ids.
- **Styles in the application**, as `AccessibilityNames.axaml` once did for ScopedEditors: they would rename the parts of every
  window the host has.
- **Setting each value on the part as its template is applied**: a handler for each control, run again for each new template,
  where a style needs neither.
- **Linking ScopedEditors' `Walker` into AppServices' tests**: it reads that family's scenes, rows and hosts, and would tie the
  two test projects together.

## Scope

**In:** the eight windows and `ThemeToggleButton`; the parts Semi and Fluent write in them; the tests' walks for accessibility and
for words; `docs/appservices.md` and the guides.

**Out:** the tables for a flyout class and for a data template that is an instance, the other caveat left of `00006`; whether an id
is unique among hidden controls too; the parts of a host's own windows; the other long texts above, a prompt, a header or a title,
each meant to be a line or two, and with them the size of `InputDialog`, which stays fixed (the maintainer's choice of 2026-12-31); `NativeErrorDialog`, which the operating system draws.

## Steps

| # | Step | Verified by |
|---|---|---|
| 1 | The three questions scroll and can be resized, and they and the alerts fit their screen (decisions 7 and 9), in a pull request of its own | A test shows each of the three with 5 lines and with 160, and finds every button whole inside the window as it opens and dragged as small as it goes; it fails on today's code. Tab reaches the message and then the buttons in today's order. The scroll bar is off with 5 lines and on with 160. In each of the three with 160 lines, Tab reaches the message and Page Down scrolls it to its end. With 5 lines each window's height is what it is today. Given a screen with less room than 720, each of the five opens within it with 160 lines, its buttons inside; given one with more, it stops at 720 |
| 2 | `DialogParts`, `DialogScroll` and the keys, with the walks, the tables, the README and the guides (decisions 1 to 6 and 8) | The walks pass under both themes, and each asserts how many parts it met before it asserts that nothing is wrong with them. A planted break for each part's name, for each id, for each key and for each place the walk reaches turns a test red. The whole solution builds with 0 warnings and its tests pass, on the pins, and on Avalonia 12.2.2 with Semi 12.2.0. A pack is validated against `2026.4.1210` |
| 3 | A release of AppServices, on the maintainer's word for it | The package installed from nuget.org alone, and its fatal-error dialog's parts read in a small app |

## Limits

- A part Semi or Fluent adds in a later version, and any part of another theme's that is built otherwise, keeps what its theme
  gives it until the package names it. The walk fails for one of Semi's or Fluent's at the raise that brings it.
- Fluent makes a text box's clear and reveal buttons as content, for a style class a host sets on the box. The dialogs set neither,
  so those buttons are never there.
- A host whose own style names a scroll bar's part in these dialogs today finds the package's name there instead. The upgrade note
  says so.
- A window's greatest height is set as it opens: dragged to a larger screen, it keeps the one it has. `InputDialog`, `FatalErrorDialog` and
  `NonFatalNoticeDialog` keep the heights they have, whatever the screen.
- The headless platform is where all of this is measured. What a screen reader says of a bar is not.

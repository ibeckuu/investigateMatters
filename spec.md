# 「調査依頼品管理アプリ」要件定義書

## 概要

営業より依頼のあった不良品調査を管理する Windows 11 スタンドアロンデスクトップアプリの作成。
大まかな機能は、①不良品調査の進捗状況の管理、②調査依頼品の処理状況の管理。
調査は調査依頼品を海外本社（LTDと呼んでいる）へ送付し、LTD からの回答をもとに見解書などを作成すれば完了となることが基本。
送付せず、国内の調査で完了する場合もある。

## 開発環境

C# (WPF) デスクトップアプリ + SQLite 
ネットワーク上で稼働することは考えない。

## テーブル構造

テーブル　salesPersons
- salesPersonID               integer, Primary Key, not null
- kanjiLast                   character varying(32), not null
- kanjiFirst                  character varying(32), not null
- kanaLast                    character varying(32), not null
- kanaFirst                   character varying(32), not null

テーブル　items
- itemNumber                  integer, Primary Key, not null
- description                 character varying(32), not null

テーブル　investigateMatters
- matterID                    integer, Primary Key, not null
- salesPerson                 integer, not null, FOREIGN KEY REFERENCES salesPersons(salesPersonID)
- customerName                character varying(32), not null
- complaintSheetNumber        character varying(32)
- tecAcceptNumber             character varying(32)
- task                        character varying(32)
- itemNumber                  integer, not null, FOREIGN KEY REFERENCES items(itemNumber)
- entryDate                   Date, not null
- dueDate                     Date
- receiveDate                 Date
- firstActionDate             Date
- firstAction                 character varying(128)
- situation                   character varying(128)
- complaintNumber             integer
- complaintOpenDate           Date
- LtdShippingDate             Date
- LtdAnswerDate               Date
- LtdAnswer                   character varying(128)
- isClosed                    boolean, DEFAULT False

テーブル　itemHandling
- handlingID                  integer, Primary Key, not null
- entryDate                   Date, not null
- receiveDate                 Date
- salesPerson                 integer, not null, FOREIGN KEY REFERENCES salesPersons(salesPersonID)
- itemNumber                  integer, not null, FOREIGN KEY REFERENCES items(itemNumber)
- receiveQty                  integer, DEFAULT 0
- AfQty                       integer, DEFAULT 0
- isClosed                    boolean, DEFAULT False
- handlingDate                Date
- returnToSalesQty            integer, DEFAULT 0
- returnToWarehouseQty        integer, DEFAULT 0
- returnToLtdQty              integer, DEFAULT 0
- scrapeQty                   integer, DEFAULT 0
- handlingDetail              character varying(256)

## 機能一覧

### 進捗管理と調査依頼品処理状況管理の切り替え機能（タブ）

基本は進捗管理状況一覧画面とし、調査依頼品処理管理機能を備える。

### 進捗管理状況一覧画面

- investigateMatters から、ID、受付日（entry_date)、営業担当、型番、完了／未完了の項目を**受付日の降順で**リスト表示する。（これ以外の画面、エクセルの表示は昇順）
- 完了の案件は薄いグレーで網掛けする
- すべて表示か未完了のみ表示かを選択するラジオボタンを配置する。（初期値は未完了のみ）
- 営業担当者の名前で検索できるテキストボックスを配置し、担当者の名前の一部を入力すると候補が表示され、その候補から選択し入力する。
- 営業担当者の名前は kanjiLast + 半角空白 + kanjiFirst を連結して表示する。
- 型番で検索できるテキストボックスを配置し、型番の一部を入力すると候補が表示され、候補から選択する。型番は半角英数字と半角記号のみ。
- リストを選択し、詳細表示ボタンを押下すると詳細表示画面に遷移する。

### 進捗管理状況詳細画面

- テーブルの各フィールドを表示、入力できる項目を配置する。
- 営業担当者のテキストボックスは上記と同様に名前の一部を入力すると候補を表示する選択式にする。
- 営業担当者の名前が候補にない場合、「新規登録しますか？」とメッセージを表示し、はい であれば営業担当者登録画面に遷移する。
- 型番表示テキストボックスは、アイテム番号の入力により候補を選択し、候補より選択する。
- アイテム番号は7桁の数字、先頭にゼロはない。（1000000 から 9999999 までの整数）
- アイテム番号のテキストボックスに7桁の数字を入力しても候補が表示されない場合、「アイテムを新規登録しますか？」とメッセージを表示し、アイテム登録画面に遷移する-。
- 日付の入力はカレンダーを表示し、カレンダーから入力する。
- 完了・未完了の項目はチェックボックスとし、チェックが入れば isClosed を True にする。
- 依頼内容（task）は「見解書作成」「簡易資料作成」「調査依頼」「Complaintオープン依頼」「その他」の選択式とし、データベースにはその文字を入力する。（初期データ入力時はこれ以外の文字、空白があるがこれらは許容する）
- 「アイテム修正」「営業担当者修正」ボタンを配置し、対応する画面・機能を用意する。
- 「EXCEL 出力」ボタンを配置し、押下されるとエクセルで案件一覧表を出力する。

### エクセル一覧表出力機能

- 案件一覧表を .xlsx ファイルにして出力する。
- ルートディレクトリに matters_template.xlsx を配置しておき、このファイルにデータを入力、ファイル名を「案件一覧表_<年月日時刻>.xlsx として保存する。年月日時刻は yyyyMMddhhmmss 形式で。
- 出力する項目は sample_matters_output.xlsx の通りとする。
- 「受領日」列（receiveDate）の隣に「受領日より2W」列を追加する、この列には receiveDate + 14日の日付を表示する。
- 「Complaint オープン日」の隣に「Complaint オープンより2M」列を追加する、この列には complaintOpenDate の2ヶ月後の同じ日を表示する。同じ日が存在しない場合、（例えば7月31日の2ヶ月後の同じ日、9月31日は存在しないので、そのような場合は月末とする）
- フォントは游ゴシック、11pt
- データのあるセルに罫線をかける。
- 完了／未完了の項目が「完了」（isClosed が TRUE） の行は薄いグレー（ lightgray 0xD3D3D3 ）で網掛け
- 未完了で、task が「見解書作成」か「簡易資料」作成は緑色（mediumseagreen 0x3CB371 
 ）で網掛け
- 上記で緑色に網掛けした行のなかで、作成当日時点で、「受領日より2W」セルの日付、および「Complaint オープンより2M」セルの日付を当日が超過している場合は、該当するセルを黄色（ yellow 0xFFFF00
） に網掛けをする。（同じ日の場合は行わない）

### 調査依頼品処理状況一覧画面

- ID、登録日、受領日、営業担当、アイテム番号、型番、受領数、AF 在庫数、完了／未完了の項目をリスト表示する。
- 完了の行はグレーの網掛けをする。
- すべて表示か未完了のみ表示かを選択するラジオボタンを配置する。（初期値は未完了のみ）
- 行を選択し、詳細表示ボタンを押下すると詳細表示画面に遷移する。

### 詳細表示画面

- itemHandling の各項目について、進捗管理と同様に入力画面を作成する。


### エクセル一覧表出力機能

- sample_itemHandling_output.xlsx の通りの書式で .xlsx ファイルを作成し、出力する。


### データ入力スクリプト作成

- サンプルファイル sample_matters_input.xlsx と sample_itemHandling_input.xlsx の形式のエクセルを読み込んでデータベースにデータをコピーするスクリプトを作成
- データ入力の際は、追加ではなく、そのたびに、データを消去し、ファイルのデータをコピーすること。


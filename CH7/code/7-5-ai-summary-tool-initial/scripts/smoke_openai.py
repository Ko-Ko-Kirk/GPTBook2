from app import OpenAISummarizer


def main() -> None:
    text = (
        "Codex 可以讀取專案、修改程式、執行測試並整理差異。"
        "開發者仍應負責設定目標、檢查結果與做最後決定。"
    )
    summarizer = OpenAISummarizer()

    print(f"model={summarizer.model}")
    print(f"summary={summarizer.summarize(text)}")


if __name__ == "__main__":
    main()

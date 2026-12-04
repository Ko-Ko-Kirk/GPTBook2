import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  metadataBase: new URL("https://magic-panda-engineering.kokokirk.chatgpt.site"),
  title: {
    default: "大魔術熊貓工程公司",
    template: "%s｜大魔術熊貓工程公司",
  },
  description:
    "協助團隊打造 AI 應用、流程自動化、網站產品與可驗收的工程系統。",
  openGraph: {
    title: "大魔術熊貓工程公司",
    description: "把複雜工程，變成看得見的成果。",
    locale: "zh_TW",
    type: "website",
    images: [
      {
        url: "/og.png",
        width: 1731,
        height: 909,
        alt: "大魔術熊貓工程公司：把複雜工程，變成看得見的成果。",
      },
    ],
  },
  twitter: {
    card: "summary_large_image",
    title: "大魔術熊貓工程公司",
    description: "把複雜工程，變成看得見的成果。",
    images: ["/og.png"],
  },
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="zh-Hant">
      <body>{children}</body>
    </html>
  );
}

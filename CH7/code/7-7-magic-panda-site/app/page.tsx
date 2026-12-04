import type { Metadata } from "next";
import { HomePage } from "./HomePage";

export const metadata: Metadata = {
  title: { absolute: "大魔術熊貓工程公司" },
  description: "把複雜工程，變成看得見的成果。",
};

export default function Home() {
  return <HomePage />;
}

import { Consent } from "./activity";
import "./style.css";
export const metadata = {
  title: "Logili — Homes of Andhra Pradesh",
  description: "Explore fictional listings in Vijayawada and Rajahmundry.",
};
export default function Layout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <body>
        <header>
          <a className="brand" href="/">
            <svg
              aria-hidden
              width="34"
              height="34"
              viewBox="0 0 36 36"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
            >
              <path d="M2 2H34V34H2Z M11 11H25V25H11Z M2 2L11 11M34 2L25 11M2 34L11 25M34 34L25 25" />
              <rect x="15" y="15" width="6" height="6" fill="currentColor" />
            </svg>
            Logili
          </a>
          <nav>
            <a href="/#homes">All homes</a>
            <a href="/?city=Vijayawada">Vijayawada</a>
            <a href="/?city=Rajahmundry">Rajahmundry</a>
          </nav>
        </header>
        {children}
        <footer>
          <strong>Logili</strong>　 /　 Local demo · Fictional listings and AI
          illustrations
          <Consent />
        </footer>
      </body>
    </html>
  );
}

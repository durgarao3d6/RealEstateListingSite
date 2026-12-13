import { Enquiry } from "../../enquiry";
import { catalogue, Home, currency, filters } from "../../catalog";
export default async function Detail({
  params,
  searchParams,
}: {
  params: Promise<{ id: string }>;
  searchParams: Promise<Record<string, string>>;
}) {
  const h = await catalogue<Home>("/" + encodeURIComponent((await params).id));
  return (
    <main className={h.city === "Vijayawada" ? "river" : ""}>
      <a href={"/?" + filters(await searchParams) + "#homes"}>
        ← Back to results
      </a>
      <section className="detail">
        <div>
          <img
            src={"/home" + h.photo + ".webp"}
            alt={"Illustration of " + h.title}
          />
          <p>Illustrative image · Fictional property #{h.id}</p>
        </div>
        <article>
          <small>
            {h.locality}　 /　 {h.city}
          </small>
          <h1>{h.title}</h1>
          <h3>{currency(h.price)}</h3>
          <p>
            {h.beds} BHK {h.kind}　·　{h.sqft.toLocaleString("en-IN")} sq ft
          </p>
          <Enquiry id={h.id} />
        </article>
      </section>
    </main>
  );
}

import { catalogue, Home, currency, filters } from "./catalog";
export default async function Page({
  searchParams,
}: {
  searchParams: Promise<Record<string, string>>;
}) {
  const raw = await searchParams,
    p = filters(raw);
  const { homes, hasMore } = await catalogue<{
    homes: Home[];
    hasMore: boolean;
  }>("?" + p);
  const river = raw.city === "Vijayawada",
    city = river || raw.city === "Rajahmundry" ? raw.city : "";
  const page = Number(p.get("page") || 0);
  function link(n: number) {
    const u = new URLSearchParams(p);
    u.set("page", String(n));
    return "/?" + u + "#homes";
  }
  return (
    <main className={river ? "river" : ""}>
      <section className="hero">
        <div>
          <small>Andhra Pradesh　 /　 {city || "The home collection"}</small>
          <h1>
            {river
              ? "Along the Krishna"
              : city
                ? "Along the Godavari"
                : "Homes with a sense of place."}
          </h1>
          <p>
            {river
              ? "Explore Patamata, Benz Circle and Poranki."
              : city
                ? "Explore Danavaipeta, Morampudi and Prakash Nagar."
                : "Explore houses, villas and apartments for sale in Vijayawada and Rajahmundry."}
          </p>
        </div>
        <img
          alt={
            river
              ? "Modern villa framed by palms"
              : "Sunlight falling into a traditional Manduva courtyard"
          }
          src={river ? "/home1.webp" : "/home0.webp"}
        />
      </section>
      <form action="/#homes" className="search">
        <label>
          City
          <select name="city" defaultValue={city}>
            <option value="">Both cities</option>
            <option>Vijayawada</option>
            <option>Rajahmundry</option>
          </select>
        </label>
        <label>
          Locality
          <select name="locality" defaultValue={raw.locality}>
            <option value="">Any locality</option>
            {[
              "Patamata",
              "Benz Circle",
              "Poranki",
              "Danavaipeta",
              "Morampudi",
              "Prakash Nagar",
            ].map((v) => (
              <option key={v}>{v}</option>
            ))}
          </select>
        </label>
        <label>
          Type
          <select name="kind" defaultValue={raw.kind}>
            <option value="">All types</option>
            <option>House</option>
            <option>Apartment</option>
            <option>Villa</option>
          </select>
        </label>
        <label>
          Bedrooms
          <select name="beds" defaultValue={raw.beds}>
            <option value="">Any BHK</option>
            {[2, 3, 4].map((n) => (
              <option key={n} value={n}>
                {n} BHK
              </option>
            ))}
          </select>
        </label>
        <label>
          Max price (₹)
          <input
            placeholder="Any budget"
            type="number"
            name="max"
            defaultValue={raw.max}
            min="1"
            max="100000000000"
          />
        </label>
        <button>Search homes →</button>
      </form>
      <section id="homes">
        <div className="line">
          <h2>{city || "Homes for sale"}</h2>
          {p.size > 0 && <a href="/#homes">Clear filters</a>}
        </div>
        {!homes.length && (
          <p>
            No homes match these filters. Try a nearby locality or a higher
            budget.
          </p>
        )}
        <div className="grid">
          {homes.map((h) => (
            <a className="card" key={h.id} href={"/property/" + h.id + "?" + p}>
              <img
                src={"/home" + h.photo + ".webp"}
                alt={"Illustration of " + h.title}
              />
              <div className="line">
                <h3>{h.title}</h3>
                <b>{currency(h.price)}</b>
              </div>
              <p>
                {h.locality}, {h.city}
              </p>
              <span>
                {h.beds} BHK {h.kind}　·　{h.sqft.toLocaleString("en-IN")} sq ft
              </span>
            </a>
          ))}
        </div>
        <nav>
          {page > 0 && <a href={link(page - 1)}>← Previous</a>}
          {hasMore && <a href={link(page + 1)}>Next homes →</a>}
        </nav>
      </section>
    </main>
  );
}

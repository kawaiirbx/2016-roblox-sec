import React from "react";
import { createUseStyles } from "react-jss";

const packages = [
  {
    title: "Starter Kit",
    items: [
      { amount: "400", price: "4.95", bonus: "50" },
      { amount: "800", price: "9.95", bonus: "200" },
      { amount: "2,000", price: "24.95", bonus: "750" },
    ],
  },
  {
    title: "Super Value",
    items: [
      { amount: "4,500", price: "49.95", bonus: "1,500", discount: "10" },
      { amount: "10,000", price: "99.95", bonus: "5,000", discount: "19" },
      { amount: "22,500", price: "199.95", bonus: "12,500", discount: "29" },
    ],
  },
];

const useStyles = createUseStyles({
  page: {
    width: "min(calc(100% - 24px), 970px)",
    margin: "0 auto",
    padding: "18px 0 32px",
    color: "#393b3d",
  },
  title: {
    margin: "0 0 10px",
    fontSize: "28px",
    fontWeight: 400,
    lineHeight: 1.2,
    "& sup": {
      position: "relative",
      top: "-.1em",
      marginLeft: "1px",
      fontSize: ".58em",
      verticalAlign: "baseline",
    },
  },
  content: {
    display: "flex",
    alignItems: "flex-start",
    justifyContent: "space-between",
    gap: "30px",
  },
  promoCard: {
    position: "relative",
    flex: "0 0 300px",
    height: "333px",
    padding: "15px",
    overflow: "hidden",
    borderTopLeftRadius: "30px",
    borderBottomRightRadius: "30px",
    background: "#191919 url('/assets/robux-linework.png') no-repeat left top / 300px auto",
    "@media(max-width: 991px)": {
      display: "none",
    },
  },
  promoBadge: {
    position: "absolute",
    top: "21px",
    left: "21px",
    width: "84px",
    height: "84px",
    filter: "brightness(0) invert(1)",
  },
  promoCharacter: {
    position: "absolute",
    top: "-8px",
    right: "-12px",
    width: "180px",
    height: "255px",
    objectFit: "contain",
  },
  promoCopy: {
    position: "absolute",
    right: "15px",
    bottom: "15px",
    left: "15px",
    margin: 0,
    color: "#fff",
    fontSize: "14px",
    lineHeight: 1.5,
  },
  productList: {
    flex: "1 1 0",
    minWidth: 0,
  },
  productSection: {
    "& + &": {
      marginTop: "20px",
    },
  },
  sectionTitle: {
    margin: "0 0 3px",
    fontSize: "23px",
    fontWeight: 300,
    lineHeight: 1.15,
  },
  productCard: {
    height: "91px",
    margin: "0 0 16px",
    padding: "14px 15px 10px 18px",
    background: "#fff",
    boxShadow: "0 0 5px #bdbdbd",
    "@media(max-width: 640px)": {
      height: "auto",
      minHeight: "91px",
      padding: "12px",
    },
    "@media(max-width: 420px)": {
      padding: "10px 8px",
    },
  },
  purchaseMain: {
    display: "flex",
    height: "38px",
    alignItems: "center",
    justifyContent: "space-between",
  },
  robuxAmount: {
    display: "flex",
    minWidth: 0,
    alignItems: "center",
    gap: "8px",
    color: "#02b757",
    fontSize: "34px",
    fontWeight: 300,
    lineHeight: 1,
    whiteSpace: "nowrap",
    "@media(max-width: 640px)": {
      gap: "5px",
      fontSize: "clamp(23px, 7vw, 32px)",
    },
  },
  robuxIcon: {
    flex: "0 0 32px",
    width: "32px",
    height: "32px",
    "@media(max-width: 640px)": {
      flexBasis: "26px",
      width: "26px",
      height: "26px",
    },
  },
  purchaseDetails: {
    flex: "0 0 240px",
    width: "240px",
    "@media(max-width: 640px)": {
      flexBasis: "42%",
      width: "42%",
    },
    "@media(max-width: 420px)": {
      flexBasis: "45%",
      width: "45%",
    },
  },
  buyButton: {
    display: "flex",
    width: "100%",
    height: "38px",
    alignItems: "center",
    justifyContent: "center",
    border: "1px solid #02b757",
    borderRadius: "3px",
    background: "#02b757",
    color: "#fff",
    fontSize: "17px",
    fontWeight: 400,
    lineHeight: 1,
    textDecoration: "none",
    "@media(max-width: 640px)": {
      height: "36px",
      fontSize: "15px",
    },
  },
  bonusCopy: {
    margin: "6px 0 0",
    color: "#aaa",
    fontSize: "12px",
    lineHeight: 1.15,
    textAlign: "right",
    whiteSpace: "nowrap",
    "& a": {
      color: "#00a2ff",
      textDecoration: "none",
    },
    "@media(max-width: 640px)": {
      fontSize: "10px",
    },
    "@media(max-width: 420px)": {
      whiteSpace: "normal",
    },
  },
  priceWrap: {
    position: "relative",
  },
  discountBadge: {
    position: "absolute",
    top: "-5px",
    left: "-16px",
    display: "flex",
    width: "48px",
    height: "48px",
    alignItems: "center",
    justifyContent: "center",
    background: "url('/assets/robux-discount.png') no-repeat center / 48px 48px",
    color: "#fff",
    fontSize: "10px",
    lineHeight: 1,
    textAlign: "center",
    "& strong": {
      fontSize: "14px",
      fontWeight: 600,
    },
  },
});

export default function RobuxPage() {
  const styles = useStyles();

  return (
    <main className={styles.page}>
      <h1 className={styles.title}>
        Buy ROBUX<sup>™</sup>
      </h1>
      <div className={styles.content}>
        <aside className={styles.promoCard} aria-label="Robux information">
          <img className={styles.promoBadge} src="/assets/robux-icon.png" alt="" />
          <img className={styles.promoCharacter} src="/assets/robux-richman.png" alt="" />
          <p className={styles.promoCopy}>
            Get ROBUX to purchase upgrades for your avatar or to buy special abilities in games.
          </p>
        </aside>
        <div className={styles.productList}>
          {packages.map((productSection) => (
            <section className={styles.productSection} key={productSection.title}>
              <h2 className={styles.sectionTitle}>{productSection.title}</h2>
              {productSection.items.map((item) => (
                <article className={styles.productCard} key={item.amount}>
                  <div className={styles.purchaseMain}>
                    <div className={styles.robuxAmount}>
                      <img className={styles.robuxIcon} src="/assets/robux-icon.png" alt="" />
                      {item.amount}
                    </div>
                    <div className={styles.purchaseDetails}>
                      <div className={styles.priceWrap}>
                        <a className={styles.buyButton} href="#">
                          Buy for ${item.price}
                        </a>
                        {item.discount && (
                          <span className={styles.discountBadge}>
                            <span><strong>{item.discount}</strong>%<br />more</span>
                          </span>
                        )}
                      </div>
                      <p className={styles.bonusCopy}>
                        Want to get {item.bonus} Bonus ROBUX? <a href="#">Join Builders Club</a>
                      </p>
                    </div>
                  </div>
                </article>
              ))}
            </section>
          ))}
        </div>
      </div>
    </main>
  );
}

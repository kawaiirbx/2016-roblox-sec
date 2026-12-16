import PromoCodes from "../components/promocodes";

const PromoCodesPage = () => <PromoCodes />;

export const getServerSideProps = async () => ({
  props: {
    title: 'Promocodes - Roktane',
  },
});

export default PromoCodesPage;

import { createUseStyles } from "react-jss";
import Link from "../../link";

const formatCount = num => {
  if (num > 99) return '99+';
  return num;
}

const useStyles = createUseStyles({
  linkEntry: {
    marginBottom: '0',
    paddingTop: '5px',
  },
  name: {
    fontSize: '16px',
    verticalAlign: 'middle',
  },
  wrapper: {
    '&:hover': {
      cursor: 'pointer',
    },
  },
  link: {
    color: 'var(--roktane-text)',
  },
  countWrapper: {
    float: 'right',
    paddingTop: '5px',
  },
  count: {
    background: 'var(--roktane-accent-light)',
    border: '1px solid var(--roktane-accent)',
    color: 'var(--roktane-text)',
    borderRadius: '10px',
    padding: '2px 7px',
  },
});

/**
 * Nav sidebar link entry
 * @param {{count?: number; name: string; icon: string; url: string; fullPageNavigation?: boolean;}} props
 * @returns 
 */
const LinkEntry = props => {
  const s = useStyles();
  const content = <div className={s.wrapper + ' hover-' + props.icon}>
    <p className={s.linkEntry}>
      <span className={props.icon}></span> <span className={s.name}>{props.name}</span>
      {props.count && <span className={s.countWrapper}>
        <span className={s.count}>{formatCount(props.count)}</span>
      </span> || null}
    </p>
  </div>;

  if (props.fullPageNavigation) {
    return <a className={s.link} href={props.url}>{content}</a>
  }

  return <Link href={props.url}>
    <a className={s.link}>{content}</a>
  </Link>
}

export default LinkEntry;
import {createUseStyles} from "react-jss";

const useForumStyles = createUseStyles({
  header: {

  },
  headerRow: {
    background: 'var(--roktane-accent-light)',
    '& th': {
      fontSize: '1.25rem',
      color: '#1e1e1f',
      fontWeight: 500,
      paddingLeft: '0.25rem',
      paddingTop: '0.5rem',
      paddingBottom: '0.5rem',
    }
  },
  bodyRow: {
    background: '#f9f9f9',
    '&:hover': {
      background: '#fbeaf0',
    },
  },
  lastPostHeader: {
    minWidth: '110px',
  },
})

export default useForumStyles;
import { useRef, useLayoutEffect } from "react";
import { outsideRingPosition } from "../ConsolidatedDashboard/combinedDashboardView.js";
import { createPortal } from "react-dom";
import styles from "../ConsolidatedDashboard/ConsolidatedDashboard.module.css";

export default function OutsideRingTooltip({anchor,children,language}){
    const ref=useRef(null);
    useLayoutEffect(()=>{
        const node=ref.current,plot=anchor.current;
        if(!node||!plot)return;
        const place=()=>{
            const rect=plot.getBoundingClientRect();
            const next=outsideRingPosition(rect,node.offsetWidth,node.scrollHeight,window.innerWidth,window.innerHeight);
            Object.assign(node.style,{left:`${next.left}px`,top:`${next.top}px`,maxHeight:`${next.maxHeight}px`,visibility:'visible'});
        };
        place();window.addEventListener('resize',place);window.addEventListener('scroll',place,true);
        return()=>{window.removeEventListener('resize',place);window.removeEventListener('scroll',place,true);};
    },[anchor,children]);
    return createPortal(<div ref={ref} role="tooltip" className={`${styles.segmentTooltip} ${styles.outsideRingTooltip}`} dir={language==='ar'?'rtl':'ltr'}>{children}</div>,document.body);
}

import React, { useCallback, useEffect, useRef, useState } from 'react';
import { motion, AnimatePresence, type Transition, type PanInfo } from 'framer-motion';

// 1. Tab sliding variants
// eslint-disable-next-line react-refresh/only-export-components
export const tabVariants = {
  enter: (dir: number) => ({
    x: dir > 0 ? '100%' : '-100%',
    opacity: 0,
  }),
  center: {
    x: 0,
    opacity: 1,
  },
  exit: (dir: number) => ({
    x: dir < 0 ? '100%' : '-100%',
    opacity: 0,
  }),
};

// 2. Custom hook to handle tab change and direction calculation automatically
// eslint-disable-next-line react-refresh/only-export-components
export function useTabDirection<T extends string>(initialTab: T, tabsOrder: T[]) {
  const [activeTab, setActiveTab] = useState<T>(initialTab);
  const [direction, setDirection] = useState(0);

  const changeTab = (tab: T) => {
    if (tab === activeTab) return;
    const currentIdx = tabsOrder.indexOf(activeTab);
    const targetIdx = tabsOrder.indexOf(tab);
    setDirection(targetIdx > currentIdx ? 1 : -1);
    setActiveTab(tab);
  };

  return { activeTab, direction, changeTab, setActiveTab };
}

// 2b. Reusable hook to smoothly scroll active tab into view horizontally and track overflow edges
// eslint-disable-next-line react-refresh/only-export-components
export function useAutoScrollActiveTab<T extends string>(activeTab: T) {
  const [containerEl, setContainerEl] = useState<HTMLDivElement | null>(null);
  const tabRefs = useRef<Partial<Record<T, HTMLButtonElement | null>>>({});
  const hasScrolledOnceRef = useRef(false);
  const [scrollEdges, setScrollEdges] = useState({
    canScrollLeft: false,
    canScrollRight: false,
  });

  const containerRef = useCallback((node: HTMLDivElement | null) => {
    setContainerEl(node);
    if (!node) {
      hasScrolledOnceRef.current = false;
    }
  }, []);

  const registerTabRef = useCallback(
    (tab: T) => (node: HTMLButtonElement | null) => {
      tabRefs.current[tab] = node;
    },
    []
  );

  const updateScrollEdges = useCallback(() => {
    if (!containerEl) return;
    const maxScrollLeft = containerEl.scrollWidth - containerEl.clientWidth;
    const canScrollLeft = containerEl.scrollLeft > 2;
    const canScrollRight = maxScrollLeft - containerEl.scrollLeft > 2;

    setScrollEdges((prev) =>
      prev.canScrollLeft === canScrollLeft && prev.canScrollRight === canScrollRight
        ? prev
        : { canScrollLeft, canScrollRight }
    );
  }, [containerEl]);

  useEffect(() => {
    if (!containerEl) return;
    const activeEl = tabRefs.current[activeTab];
    if (!activeEl) return;

    const maxScrollLeft = Math.max(0, containerEl.scrollWidth - containerEl.clientWidth);
    const containerRect = containerEl.getBoundingClientRect();
    const activeRect = activeEl.getBoundingClientRect();
    const activeCenterInScroll =
      containerEl.scrollLeft + (activeRect.left - containerRect.left) + activeRect.width / 2;
    const targetLeft = Math.max(
      0,
      Math.min(activeCenterInScroll - containerEl.clientWidth / 2, maxScrollLeft)
    );

    const prefersReducedMotion =
      typeof window !== 'undefined' &&
      window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    const behavior: ScrollBehavior =
      !hasScrolledOnceRef.current || prefersReducedMotion ? 'auto' : 'smooth';
    hasScrolledOnceRef.current = true;

    if (Math.abs(containerEl.scrollLeft - targetLeft) > 1) {
      containerEl.scrollTo({ left: targetLeft, behavior });
    }

    updateScrollEdges();
  }, [activeTab, containerEl, updateScrollEdges]);

  useEffect(() => {
    if (!containerEl) return;

    updateScrollEdges();
    containerEl.addEventListener('scroll', updateScrollEdges, { passive: true });
    window.addEventListener('resize', updateScrollEdges);

    const resizeObserver =
      typeof ResizeObserver !== 'undefined' ? new ResizeObserver(updateScrollEdges) : null;
    resizeObserver?.observe(containerEl);

    return () => {
      containerEl.removeEventListener('scroll', updateScrollEdges);
      window.removeEventListener('resize', updateScrollEdges);
      resizeObserver?.disconnect();
    };
  }, [containerEl, updateScrollEdges]);

  return {
    containerRef,
    registerTabRef,
    canScrollLeft: scrollEdges.canScrollLeft,
    canScrollRight: scrollEdges.canScrollRight,
  };
}

// 3. TabUnderline component for sliding indicator underline
interface TabUnderlineProps {
  layoutId?: string;
  color?: string;
  height?: number | string;
  bottom?: number | string;
  left?: number | string;
  right?: number | string;
  borderRadius?: number | string;
  stiffness?: number;
  damping?: number;
  style?: React.CSSProperties;
  transition?: Transition;
}

export function TabUnderline({
  layoutId = 'activeTabUnderline',
  color = '#10b981',
  height = '2px',
  bottom = 0,
  left = '10px',
  right = '10px',
  borderRadius = '2px',
  stiffness = 350,
  damping = 28,
  style,
  transition
}: TabUnderlineProps) {
  return (
    <motion.div
      layoutId={layoutId}
      style={{
        position: 'absolute',
        bottom,
        left,
        right,
        height,
        backgroundColor: color,
        borderRadius,
        ...style
      }}
      transition={transition || { type: 'spring', stiffness, damping }}
    />
  );
}

// 4. TabContentSlider component to wrap tabs view content
interface TabContentSliderProps {
  activeTab: string;
  direction: number;
  children: React.ReactNode;
  className?: string;
  stiffness?: number;
  damping?: number;
  transition?: Transition;
  enableSwipe?: boolean;
  tabs?: string[];
  onTabChange?: (tab: string) => void;
  style?: React.CSSProperties;
  contentStyle?: React.CSSProperties;
}

export function TabContentSlider({ 
  activeTab, 
  direction, 
  children, 
  className,
  stiffness = 350,
  damping = 28,
  transition,
  enableSwipe = false,
  tabs,
  onTabChange,
  style,
  contentStyle
}: TabContentSliderProps) {
  const currentIdx = tabs ? tabs.indexOf(activeTab) : -1;
  const isFirst = currentIdx === 0;
  const isLast = tabs ? currentIdx === tabs.length - 1 : false;

  const dragElasticValue = tabs ? {
    left: isLast ? 0 : 0.4,
    right: isFirst ? 0 : 0.4
  } : 0.4;

  const handleDragEnd = (_event: MouseEvent | TouchEvent | PointerEvent, info: PanInfo) => {
    if (!tabs || !onTabChange || currentIdx === -1) return;

    const swipeThreshold = 80;
    const swipeVelocity = 0.5;
    const offset = info.offset.x;
    const velocity = info.velocity.x;

    if (offset < -swipeThreshold || velocity < -swipeVelocity) {
      if (currentIdx < tabs.length - 1) {
        onTabChange(tabs[currentIdx + 1]);
      }
    } else if (offset > swipeThreshold || velocity > swipeVelocity) {
      if (currentIdx > 0) {
        onTabChange(tabs[currentIdx - 1]);
      }
    }
  };

  return (
    <div 
      className={className} 
      style={{ 
        overflow: 'hidden', 
        position: 'relative', 
        width: '100%',
        display: 'flex',
        flexDirection: 'column',
        flex: 1,
        ...style 
      }}
    >
      <AnimatePresence initial={false} custom={direction} mode="popLayout">
        <motion.div
          key={activeTab}
          custom={direction}
          variants={tabVariants}
          initial="enter"
          animate="center"
          exit="exit"
          transition={transition || {
            x: { type: 'spring', stiffness, damping },
            opacity: { duration: 0.12 }
          }}
          style={{ 
            width: '100%',
            height: '100%',
            display: 'flex',
            flexDirection: 'column',
            flex: 1,
            ...contentStyle 
          }}
          {...(enableSwipe ? {
            drag: 'x',
            dragConstraints: { left: 0, right: 0 },
            dragElastic: dragElasticValue,
            onDragEnd: handleDragEnd
          } : {})}
        >
          {children}
        </motion.div>
      </AnimatePresence>
    </div>
  );
}

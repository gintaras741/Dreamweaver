import { graphlib, layout } from '@dagrejs/dagre';
import {
  Background,
  BackgroundVariant,
  Handle,
  MarkerType,
  Position,
  ReactFlow,
  ReactFlowProvider,
  useReactFlow,
  type Edge,
  type Node,
  type NodeProps,
} from '@xyflow/react';
import '@xyflow/react/dist/base.css';
import { Maximize, Network, ZoomIn, ZoomOut } from 'lucide-react';
import { useMemo, useState } from 'react';

import type { ArticleType, GraphDto } from '@/api/generated/model';
import { Button, EmptyState, Tooltip } from '@/components/ui';
import { TypeFilter } from '@/features/articles/TypeFilter';
import { ARTICLE_TYPES } from '@/lib/article-types';
import { cn } from '@/lib/cn';

const NODE_WIDTH = 190;
const NODE_HEIGHT = 44;

type ArticleNodeData = { title: string; type: ArticleType; onOpen: (id: string) => void };
type ArticleNode = Node<ArticleNodeData, 'article'>;

/** An article on the graph: a button (keyboard reachable) that opens the article preview. */
function ArticleNodeView({ id, data }: NodeProps<ArticleNode>) {
  const meta = ARTICLE_TYPES[data.type];
  return (
    <>
      <Handle type="target" position={Position.Left} className="opacity-0" isConnectable={false} />
      <button
        type="button"
        onClick={() => data.onOpen(id)}
        className={cn(
          'flex w-full items-center gap-2 rounded-sm border border-hairline bg-surface-raised px-3 text-left text-sm text-ink transition-colors duration-fast hover:border-accent',
          'h-11',
        )}
        style={{ width: NODE_WIDTH }}
      >
        <meta.icon className={cn('size-4 shrink-0', meta.ink)} aria-label={meta.label} />
        <span className="truncate">{data.title}</span>
      </button>
      <Handle type="source" position={Position.Right} className="opacity-0" isConnectable={false} />
    </>
  );
}

const nodeTypes = { article: ArticleNodeView };

/** Left-to-right layered layout (dagre), so chains of relationships read like sentences. */
function layoutGraph(graph: GraphDto, visibleIds: Set<string>) {
  const g = new graphlib.Graph();
  g.setGraph({ rankdir: 'LR', nodesep: 24, ranksep: 110, marginx: 20, marginy: 20 });
  g.setDefaultEdgeLabel(() => ({}));
  for (const node of graph.nodes) {
    if (visibleIds.has(node.id)) g.setNode(node.id, { width: NODE_WIDTH, height: NODE_HEIGHT });
  }
  for (const edge of graph.edges) {
    if (visibleIds.has(edge.source) && visibleIds.has(edge.target))
      g.setEdge(edge.source, edge.target);
  }
  layout(g);
  return (id: string) => {
    const p = g.node(id);
    return { x: p.x - NODE_WIDTH / 2, y: p.y - NODE_HEIGHT / 2 };
  };
}

interface WorldGraphProps {
  graph: GraphDto;
  onOpenArticle: (articleId: string) => void;
}

export function WorldGraph(props: WorldGraphProps) {
  return (
    <ReactFlowProvider>
      <GraphCanvas {...props} />
    </ReactFlowProvider>
  );
}

function GraphCanvas({ graph, onOpenArticle }: WorldGraphProps) {
  const [focusType, setFocusType] = useState<ArticleType | null>(null);
  const flow = useReactFlow();

  const { nodes, edges } = useMemo(() => {
    // With a type selected: articles of that type plus everything directly connected to them.
    const ofType = new Set(
      graph.nodes.filter((n) => !focusType || n.type === focusType).map((n) => n.id),
    );
    const visible = new Set(ofType);
    if (focusType) {
      for (const e of graph.edges) {
        if (ofType.has(e.source)) visible.add(e.target);
        if (ofType.has(e.target)) visible.add(e.source);
      }
    }
    const position = layoutGraph(graph, visible);

    const flowNodes: ArticleNode[] = graph.nodes
      .filter((n) => visible.has(n.id))
      .map((n) => ({
        id: n.id,
        type: 'article',
        position: position(n.id),
        data: { title: n.title, type: n.type, onOpen: onOpenArticle },
        draggable: true,
        selectable: false,
        // Neighbours pulled in by the type filter are shown dimmer.
        style: { opacity: ofType.has(n.id) ? 1 : 0.55 },
      }));

    const flowEdges: Edge[] = graph.edges
      .filter((e) => visible.has(e.source) && visible.has(e.target))
      .filter((e) => !focusType || ofType.has(e.source) || ofType.has(e.target))
      .map((e) => ({
        id: e.id,
        source: e.source,
        target: e.target,
        label: e.type,
        markerEnd: { type: MarkerType.ArrowClosed, color: 'var(--color-hairline-strong)' },
        style: { stroke: 'var(--color-hairline-strong)', strokeWidth: 1.25 },
        labelStyle: { fill: 'var(--color-ink-muted)', fontSize: 11, fontFamily: 'var(--font-ui)' },
        labelBgStyle: { fill: 'var(--color-surface)' },
        labelBgPadding: [4, 2] as [number, number],
      }));

    return { nodes: flowNodes, edges: flowEdges };
  }, [graph, focusType, onOpenArticle]);

  if (graph.nodes.length === 0) {
    return (
      <EmptyState icon={<Network className="size-6" />} title="Nothing to draw yet">
        Add articles and connect them, and the graph shows how they relate.
      </EmptyState>
    );
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <TypeFilter value={focusType} onChange={setFocusType} />
        <div className="flex gap-1">
          <Tooltip content="Zoom in">
            <Button
              size="icon-sm"
              variant="secondary"
              aria-label="Zoom in"
              onClick={() => void flow.zoomIn()}
            >
              <ZoomIn className="size-4" />
            </Button>
          </Tooltip>
          <Tooltip content="Zoom out">
            <Button
              size="icon-sm"
              variant="secondary"
              aria-label="Zoom out"
              onClick={() => void flow.zoomOut()}
            >
              <ZoomOut className="size-4" />
            </Button>
          </Tooltip>
          <Tooltip content="Fit everything in view">
            <Button
              size="icon-sm"
              variant="secondary"
              aria-label="Fit everything in view"
              onClick={() => void flow.fitView({ padding: 0.15, duration: 300 })}
            >
              <Maximize className="size-4" />
            </Button>
          </Tooltip>
        </div>
      </div>
      <div className="h-140 overflow-hidden rounded-md border border-hairline bg-surface-sunken md:h-180">
        <ReactFlow
          // Re-fit whenever the filter changes the set of nodes.
          key={focusType ?? 'all'}
          nodes={nodes}
          edges={edges}
          nodeTypes={nodeTypes}
          fitView
          fitViewOptions={{ padding: 0.15 }}
          minZoom={0.2}
          maxZoom={2}
          nodesConnectable={false}
          nodesFocusable={false}
          edgesFocusable={false}
        >
          <Background
            variant={BackgroundVariant.Dots}
            gap={22}
            size={1}
            color="var(--color-hairline)"
          />
        </ReactFlow>
      </div>
      <p className="text-sm text-ink-faint">
        Drag to move around, scroll or pinch to zoom. Select an article to preview it.
      </p>
    </div>
  );
}
